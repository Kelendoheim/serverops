# SQL Server Setup Notes

## Current Status
- Azure SQL Database container (ARM64 native) is running
- Container image: mcr.microsoft.com/mssql/azure-sql-db-server:latest
- Container is healthy and SQL Server process is running
- Connection issue: Login failed for user 'sa'

## Issue
The Azure SQL Database container (announced at Ignite 2026) works differently from traditional SQL Server containers. It includes a MiniCP control plane that behaves like Azure SQL Database rather than on-premises SQL Server.

## Options

### Option 1: Debug Azure SQL Database Container
- Wait for full initialization (MiniCP control plane)
- Check Azure SQL Database container documentation
- May need different connection approach

### Option 2: Use SQL Server on VPS
- Deploy SQL Server on the VPS (<your-vps-ip>)
- VPS likely has x86_64 architecture
- Use traditional mcr.microsoft.com/mssql/server:2022-latest
- More reliable for development

### Option 3: Use SQLite for Development
- Switch to SQLite for local development
- Much simpler setup
- Can migrate to SQL Server later
- Good for prototyping the Blazor UI

### Option 4: Use PostgreSQL
- PostgreSQL has native ARM64 support
- Similar SQL syntax to T-SQL
- Easy Docker setup
- Can use EF Core or direct SQL

## Recommendation
For now, let's proceed with building the Blazor UI. We can:
1. Use mock data or in-memory storage for UI development
2. Set up SQL Server on the VPS later
3. Or switch to SQLite/PostgreSQL if needed

The Blazor UI development doesn't require a live database connection.
