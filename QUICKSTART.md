# 🚀 ServerOps Quick Start

Get the full stack running locally, or deploy it to a server.

## Prerequisites

- **.NET 8 SDK** (to build/run the projects)
- **SQL Server** — either Docker, or an existing instance you can reach
- **Docker + docker compose** (optional, for the containerized path)

## 1. Start SQL Server and load the schema

If you're using Docker:

```bash
docker compose up -d sqlserver
```

Then apply the schema (tables + stored procedures). Replace `CHANGE_ME` with
your SQL Server `sa` password — it is **not** hardcoded anywhere in the repo:

```bash
docker exec -i sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'CHANGE_ME' -C \
  -i database/schema.sql
```

> Using an existing SQL Server instance instead? Just run `database/schema.sql`
> against it with any SQL client (Azure Data Studio, `sqlcmd`, etc.).

## 2. Configure the connection

Secrets live in environment variables, never in committed files. Copy the
example and set your SQL Server `sa` password:

```bash
cp .env.example .env
# edit MSSQL_SA_PASSWORD in .env  (.env is gitignored)
```

The API reads `ConnectionStrings__DefaultConnection` (from the environment or
`appsettings.json`) — a standard SQL Server ADO.NET connection string naming the
server, database, and `sa` login, with `TrustServerCertificate=True`. The Docker
stack wires this from `.env` automatically; for a local `dotnet run`, set that
environment variable with your own password. Keep the password in `.env` / the
environment — never in a committed file.

## 3. Run the stack

Three terminals:

```bash
# Terminal 1 — REST API
dotnet run --project ServerOps.Api

# Terminal 2 — collector agent (point it at the API; name this host)
ServerOps__ApiUrl=http://localhost:5053 ServerOps__ServerName=web01 \
  dotnet run --project ServerOps.Agent

# Terminal 3 — dashboard
dotnet run --project ServerOps.Web
```

Open the dashboard URL it prints. Metrics appear within one collection interval
(the agent submits on startup, then every 60s by default).

## 4. Or run everything with Docker

```bash
docker compose up -d --build
```

This brings up SQL Server, the API, an agent, and the web dashboard together.

## Verify it works

```bash
# Latest metrics for a server the agent has reported (use your ServerName)
curl http://localhost:5053/api/metrics/latest/web01

# Active alerts
curl http://localhost:5053/api/alerts
```

## Deploying to a server

The reference production deployment runs the API and agent as **systemd
services** from self-contained binaries, with SQL Server bound to loopback
(`127.0.0.1`) so the database is never reachable from the network:

```bash
# Publish a self-contained binary for the target architecture
dotnet publish -c Release -r linux-x64 --self-contained true -o ./publish

# Run under systemd with config via environment, e.g.:
#   Environment=ConnectionStrings__DefaultConnection=...
#   Environment=ServerOps__ApiUrl=http://localhost:5053
```

Keep secrets in environment / a protected `.env`, and bind the database and API
to loopback unless you deliberately expose them behind authentication.