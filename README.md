# 🖥️ ServerOps

**Self-hosted server operations dashboard — metrics, services, security checks, and alerting for your homelab or small fleet, without the SaaS bill.**

ServerOps is a .NET 8 platform that collects system metrics from Linux servers, stores them in SQL Server through hand-written T-SQL stored procedures, and streams them to a real-time Blazor dashboard. Run it on a VPS or homelab box and keep one eye on CPU, memory, disk, network, systemd services, and security posture — with threshold-based alerting built in.

## Why ServerOps?

- **It's yours.** No telemetry phoning home, no per-host pricing. Runs comfortably on a small VPS.
- **Real database engineering.** Ingestion, time-series history, and threshold alerting are driven by T-SQL stored procedures — not an ORM hiding the SQL.
- **Real-time by default.** SignalR pushes updates to the dashboard; nothing polls, nothing needs refreshing.
- **Security-aware.** Every collection cycle also runs audit checks (fail2ban, UFW, pending security updates) alongside the metrics.

## Architecture

```
┌───────────────┐   POST /api/metrics/submit   ┌───────────────┐
│ ServerOps.    │ ───────────────────────────▶ │ ServerOps.    │
│ Agent         │   (metrics bundle, ~60s)     │ Api           │
│ (collector)   │                              │ (ASP.NET Core)│
└───────────────┘                              └───────┬───────┘
                                                      │ T-SQL stored procs
                                                      ▼
┌───────────────┐   live queries / SignalR     ┌───────────────┐
│ ServerOps.    │ ◀────────────────────────── │ SQL Server    │
│ Web           │                              │ + schema.sql  │
│ (Blazor)      │                              └───────────────┘
└───────────────┘
```

| Project | Role |
|---|---|
| **ServerOps.Agent** | Lightweight collector. Reads CPU/mem/disk/network/uptime from `/proc`, systemd service state via `systemctl`, and security-audit signals. POSTs a metrics bundle to the API on an interval. |
| **ServerOps.Api** | ASP.NET Core 8 REST API. Persists metrics through stored procedures, evaluates thresholds into alerts, and serves history + service status. |
| **ServerOps.Web** | Blazor Server dashboard. Metric cards, color-coded thresholds, an actionable alerts table, and service badges — updated live over SignalR. |
| **ServerOps.Shared** | Models and DTOs shared across the three projects. |

## What it does

- **Real-time system metrics** — CPU, memory, disk, network I/O, uptime, load average.
- **Service monitoring** — systemd unit state (active / inactive / failed) across the host.
- **Security audit checks** — fail2ban status, UFW firewall state, pending security updates.
- **Threshold alerting** — configurable CPU/memory/disk thresholds raise alerts automatically.
- **Historical metrics** — time-series queries aggregated in T-SQL.
- **Live dashboard** — SignalR updates, no polling; falls back to mock data if the API is unreachable.

## Tech stack

- **.NET 8** / ASP.NET Core Web API
- **Blazor Server** + SignalR for the real-time UI
- **SQL Server** with hand-written **T-SQL stored procedures** (Microsoft.Data.SqlClient — no EF)
- **Docker** / docker-compose for containerized deployment, or bare binaries under **systemd**

## Database

`database/schema.sql` defines the full schema — **6 tables** and **10 stored procedures**:

- **Tables:** `Servers`, `SystemMetrics`, `ServiceStatus`, `ContainerStatus`, `SecurityAudits`, `Alerts`
- **Procedures:** `sp_RegisterServer`, `sp_InsertSystemMetrics`, `sp_GetLatestMetrics`, `sp_GetMetricsHistory`, `sp_CheckThresholdAlerts`, `sp_GetActiveAlerts`, `sp_AcknowledgeAlert`, `sp_ResolveAlert`, `sp_GetServiceStatus`, `sp_CleanupOldMetrics`

Indexes are tuned for time-series reads (latest + recent-history lookups by server and timestamp).

## API surface

| Method | Route | Purpose |
|---|---|---|
| `POST` | `/api/metrics/submit` | Agent submits a metrics bundle |
| `GET` | `/api/metrics/latest/{server}` | Most recent metrics for a server |
| `GET` | `/api/metrics/history/{server}?hoursBack=24` | Time-series history |
| `GET` | `/api/alerts?serverName=` | Active alerts |
| `POST` | `/api/alerts/{id}/acknowledge` | Acknowledge an alert |
| `POST` | `/api/alerts/{id}/resolve` | Resolve an alert |
| `GET` | `/api/services/{server}` | Service status per server |

## Getting started

See **[QUICKSTART.md](QUICKSTART.md)** for the full walkthrough. The short version:

```bash
# 1. Start SQL Server and apply the schema
docker compose up -d sqlserver
#    ...then load database/schema.sql (see QUICKSTART)

# 2. Configure the connection via environment (never commit secrets)
cp .env.example .env   # edit MSSQL_SA_PASSWORD

# 3. Run the pieces
dotnet run --project ServerOps.Api     # REST API
dotnet run --project ServerOps.Agent   # collector (point ServerOps__ApiUrl at the API)
dotnet run --project ServerOps.Web     # dashboard
```

Or bring the whole stack up with `docker compose up -d --build`.

## Deployment

Two supported shapes:

- **Containerized** — `docker compose up -d --build` runs SQL Server, API, agent, and web together. Secrets come from a gitignored `.env` (see `.env.example`).
- **Bare-metal / systemd** — publish self-contained binaries (`dotnet publish -r linux-x64 --self-contained`) and run the API and agent as systemd services. This is how the reference deployment runs in production, with SQL Server bound to loopback so the database is never exposed to the network.

## Security notes

- **No hardcoded credentials.** Secrets are read from environment / `.env`; `.env.example` documents what's needed and `.env` is gitignored.
- **Database stays local.** In the reference deployment SQL Server listens on `127.0.0.1` only — reachable by the API on the same host, unreachable from the internet.
- **Audit-aware.** The agent reports firewall / fail2ban / patch state so gaps are visible on the dashboard.

## Status

Running in production: SQL Server 2022 + API + collector agent deployed on a VPS, all under systemd, submitting and serving live metrics on a 60-second cycle.