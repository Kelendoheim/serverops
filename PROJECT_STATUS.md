# ServerOps Dashboard — Project Status

## What's Built

### Core Architecture (4 projects)
1. **ServerOps.Api** — REST API for metrics ingestion
   - Database service with T-SQL stored procedures
   - Controllers for metrics, alerts, and service status
   - SQL Server connection with Microsoft.Data.SqlClient

2. **ServerOps.Agent** — Lightweight data collector
   - Linux system metrics (CPU, memory, disk, network, uptime, load average)
   - Service status collection via systemctl
   - Security audit checks (fail2ban, UFW, updates)
   - Sends metrics to API every 60 seconds (configurable)

3. **ServerOps.Web** — Blazor Server dashboard (template created, UI pending)

4. **ServerOps.Shared** — Common models and DTOs
   - Server, SystemMetrics, ServiceStatus, ContainerStatus, SecurityAudit, Alert
   - DTOs for API communication

### Database Schema
- Tables: Servers, SystemMetrics, ServiceStatus, ContainerStatus, SecurityAudits, Alerts
- Stored procedures:
  - `sp_RegisterServer` — Register/update server
  - `sp_InsertSystemMetrics` — Insert metrics snapshot
  - `sp_GetLatestMetrics` — Get most recent metrics
  - `sp_GetMetricsHistory` — Get historical metrics (time-series)
  - `sp_CheckThresholdAlerts` — Generate alerts on CPU/memory/disk thresholds
  - `sp_GetActiveAlerts` — List unresolved alerts
  - `sp_AcknowledgeAlert` / `sp_ResolveAlert` — Alert management
  - `sp_GetServiceStatus` — Get latest service status per service
  - `sp_CleanupOldMetrics` — Purge old data

### Infrastructure
- Docker Compose setup (SQL Server, API, Agent, Web)
- Dockerfiles for each project
- .gitignore configured
- README with architecture overview

## What's Next

### Immediate (to make it functional)
1. **Blazor Dashboard UI** — Build the actual monitoring dashboard
   - Real-time metrics display
   - Service status table
   - Alert list with acknowledge/resolve
   - Historical charts (CPU, memory, disk over time)
   - Security audit summary

2. **Alerting Integration**
   - Email notifications (SMTP)
   - Telegram bot notifications
   - Alert routing rules

3. **Deployment**
   - Set up SQL Server (Express or existing instance)
   - Deploy API + Agent to VPS/Spark
   - Configure connection strings and secrets

### Nice-to-Have
- Container monitoring (Podman/Docker integration)
- Log aggregation view
- Multi-server comparison dashboard
- Email/Telegram alert customization
- Metrics retention policies
- API authentication (currently open)

## Tech Stack
- .NET 8.0 (LTS)
- ASP.NET Core Web API
- Blazor Server (real-time UI)
- SQL Server with T-SQL stored procedures
- SignalR (built into Blazor Server)
- Docker + docker-compose

## Key Features for Resume
- **T-SQL stored procedures** for complex queries and alert logic (KPOM strength)
- **Real-time monitoring** with Blazor Server + SignalR
- **REST API design** for distributed data collection
- **Security auditing** integration
- **Production-ready architecture** with Docker deployment
- **AI-assisted development** story (built with HAL collaboration)

## Build Status
✅ Solution builds successfully
⚠️ 9 warnings about net10.0 packages (harmless, can suppress or upgrade to net10.0)
❌ Blazor UI not yet implemented (template only)

## Quick Start (Local Development)
```bash
# Start SQL Server
docker-compose up -d sqlserver

# Run API
dotnet run --project ServerOps.Api

# Run Agent (configure server name in appsettings.json)
dotnet run --project ServerOps.Agent

# Run Web (once UI is built)
dotnet run --project ServerOps.Web
```

## Configuration
Edit `appsettings.json` in each project:
- **API**: Connection string, logging
- **Agent**: Server name, API URL, collection interval
- **Web**: API URL (pending)
