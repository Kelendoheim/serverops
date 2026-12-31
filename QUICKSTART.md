# ServerOps Dashboard — Quick Start Guide

## What You Have

A complete .NET 8 solution with:
- **API** that accepts metrics from agents and stores them in SQL Server
- **Agent** that collects system metrics, service status, and security audits from Linux servers
- **Blazor Server dashboard** (template ready for UI implementation)
- **Database schema** with T-SQL stored procedures for metrics aggregation and alerting
- **Docker Compose** setup for full-stack deployment

## Project Structure

```
serverops/
├── ServerOps.Api/          # REST API + database service
├── ServerOps.Agent/        # Linux metrics collector
├── ServerOps.Web/          # Blazor Server dashboard (UI pending)
├── ServerOps.Shared/       # Common models and DTOs
├── database/
│   └── schema.sql          # T-SQL schema + stored procedures
├── docker-compose.yml      # Full-stack deployment
└── PROJECT_STATUS.md       # Detailed status and next steps
```

## Next Steps

### 1. Build the Blazor Dashboard UI
The template is there, but you need to build the actual monitoring pages:
- Real-time metrics display (CPU, memory, disk, network)
- Service status table
- Alert list with acknowledge/resolve buttons
- Historical charts
- Security audit summary

### 2. Set Up SQL Server
Options:
- **Local Docker**: `docker-compose up -d sqlserver`
- **Existing instance**: Update connection string in `appsettings.json`
- **SQL Server Express**: Free, sufficient for home lab

### 3. Deploy to Your Servers
- **VPS**: Deploy API + one agent instance
- **Spark**: Deploy another agent instance
- Both agents send metrics to the central API

### 4. Configure Alerting
- Email (SMTP) notifications
- Telegram bot notifications
- Threshold rules (CPU > 90%, memory > 95%, disk > 90%)

## Local Development

```bash
# Start SQL Server
cd ~/projects/serverops
docker-compose up -d sqlserver

# Wait for SQL Server to initialize, then run the schema
docker exec -i serverops-sqlserver-1 /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P YourSt…as < database/schema.sql

# Run API (terminal 1)
dotnet run --project ServerOps.Api

# Run Agent (terminal 2)
dotnet run --project ServerOps.Agent

# Run Web (terminal 3, once UI is built)
dotnet run --project ServerOps.Web
```

## Configuration

### API (`ServerOps.Api/appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=ServerOps;User Id=sa;Password=YourSt…True"
  }
}
```

### Agent (`ServerOps.Agent/appsettings.json`)
```json
{
  "ServerOps": {
    "ServerName": "spark",
    "ApiUrl": "http://localhost:5000",
    "CollectionInterval": 60
  }
}
```

## What This Showcases for the Job

1. **T-SQL stored procedures** — Complex queries, threshold alerting, time-series aggregation
2. **REST API design** — Distributed data collection from multiple servers
3. **Real-time monitoring** — Blazor Server + SignalR for live updates
4. **Security auditing** — Fail2ban, firewall, updates checks
5. **Production architecture** — Docker deployment, configuration management
6. **AI-assisted development** — Built with HAL collaboration (your inLogic story)

## Git Repo

Already initialized with initial commit. Ready to push to GitHub when you want it public.

```bash
# Create repo on GitHub, then:
git remote add origin https://github.com/Kelendoheim/serverops.git
git push -u origin main
```

## Questions?

- **Where to start?** Build the Blazor dashboard UI
- **Need help with UI?** I can build the dashboard components
- **Want to deploy now?** Set up SQL Server and run the agents
- **Resume/cover letter?** Wait until the project is functional and deployed
