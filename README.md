# ServerOps Dashboard

Home server operations dashboard built with ASP.NET Core 8, SQL Server, and Blazor.

## Architecture

- **ServerOps.Api**: REST API for metrics ingestion and data access
- **ServerOps.Agent**: Lightweight agent that runs on monitored servers
- **ServerOps.Web**: Blazor Server dashboard for real-time monitoring
- **ServerOps.Shared**: Common models and DTOs

## Features

- Real-time system metrics (CPU, memory, disk, network)
- Service monitoring (systemd)
- Container monitoring (Podman/Docker)
- Security audit checks
- Alerting with email and Telegram notifications
- Historical metrics with T-SQL aggregation

## Tech Stack

- .NET 8.0
- ASP.NET Core Web API
- Blazor Server (real-time UI)
- SQL Server with T-SQL stored procedures
- SignalR for live updates
- Docker for deployment

## Database

The schema includes:
- Stored procedures for metrics aggregation
- Threshold-based alert generation
- Automatic cleanup of old metrics
- Efficient indexing for time-series queries

## Development

```bash
# Restore dependencies
dotnet restore

# Build
dotnet build

# Run API
dotnet run --project ServerOps.Api

# Run Agent (configure server name in appsettings.json)
dotnet run --project ServerOps.Agent

# Run Web Dashboard
dotnet run --project ServerOps.Web
```

## Deployment

```bash
# Build Docker images
docker-compose build

# Start services
docker-compose up -d
```

## Configuration

Configure via `appsettings.json` or environment variables:
- Database connection string
- API endpoints
- Alert thresholds
- Telegram bot token (optional)
- SMTP settings (optional)
