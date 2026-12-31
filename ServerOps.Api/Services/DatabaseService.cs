using Microsoft.Data.SqlClient;
using ServerOps.Shared.Models;

namespace ServerOps.Api.Services;

public interface IDatabaseService
{
    Task<int> RegisterServerAsync(string name, string hostname, string location, string? description = null);
    Task InsertSystemMetricsAsync(string serverName, SystemMetricsDto metrics);
    Task<SystemMetricsDto?> GetLatestMetricsAsync(string serverName);
    Task<List<SystemMetricsDto>> GetMetricsHistoryAsync(string serverName, int hoursBack = 24);
    Task CheckThresholdAlertsAsync(string serverName);
    Task<List<Alert>> GetActiveAlertsAsync(string? serverName = null);
    Task AcknowledgeAlertAsync(long alertId);
    Task ResolveAlertAsync(long alertId);
    Task<List<ServiceStatus>> GetServiceStatusAsync(string serverName, string? statusFilter = null);
}

public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseService> _logger;

    public DatabaseService(IConfiguration configuration, ILogger<DatabaseService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new ArgumentNullException("ConnectionStrings:DefaultConnection");
        _logger = logger;
    }

    public async Task<int> RegisterServerAsync(string name, string hostname, string location, string? description = null)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_RegisterServer", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };
        
        command.Parameters.AddWithValue("@Name", name);
        command.Parameters.AddWithValue("@Hostname", hostname);
        command.Parameters.AddWithValue("@Location", location);
        command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        
        _logger.LogInformation("Registered server {ServerName}", name);
        return result is int id ? id : 0;
    }

    public async Task InsertSystemMetricsAsync(string serverName, SystemMetricsDto metrics)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_InsertSystemMetrics", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", serverName);
        command.Parameters.AddWithValue("@CpuUsagePercent", metrics.CpuUsagePercent);
        command.Parameters.AddWithValue("@MemoryUsedMb", metrics.MemoryUsedMb);
        command.Parameters.AddWithValue("@MemoryTotalMb", metrics.MemoryTotalMb);
        command.Parameters.AddWithValue("@DiskUsedGb", metrics.DiskUsedGb);
        command.Parameters.AddWithValue("@DiskTotalGb", metrics.DiskTotalGb);
        command.Parameters.AddWithValue("@NetworkBytesReceived", (long)metrics.NetworkBytesReceived);
        command.Parameters.AddWithValue("@NetworkBytesSent", (long)metrics.NetworkBytesSent);
        command.Parameters.AddWithValue("@UptimeSeconds", (long)metrics.UptimeSeconds);
        command.Parameters.AddWithValue("@LoadAverage1", metrics.LoadAverage1);
        command.Parameters.AddWithValue("@LoadAverage5", metrics.LoadAverage5);
        command.Parameters.AddWithValue("@LoadAverage15", metrics.LoadAverage15);

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
        
        _logger.LogDebug("Inserted metrics for {ServerName}", serverName);
    }

    public async Task<SystemMetricsDto?> GetLatestMetricsAsync(string serverName)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetLatestMetrics", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", serverName);
        await connection.OpenAsync();

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new SystemMetricsDto
            {
                CpuUsagePercent = Convert.ToDouble(reader["CpuUsagePercent"]),
                MemoryUsedMb = Convert.ToDouble(reader["MemoryUsedMb"]),
                MemoryTotalMb = Convert.ToDouble(reader["MemoryTotalMb"]),
                DiskUsedGb = Convert.ToDouble(reader["DiskUsedGb"]),
                DiskTotalGb = Convert.ToDouble(reader["DiskTotalGb"]),
                NetworkBytesReceived = Convert.ToDouble(reader["NetworkBytesReceived"]),
                NetworkBytesSent = Convert.ToDouble(reader["NetworkBytesSent"]),
                UptimeSeconds = Convert.ToDouble(reader["UptimeSeconds"]),
                LoadAverage1 = Convert.ToInt32(reader["LoadAverage1"]),
                LoadAverage5 = Convert.ToInt32(reader["LoadAverage5"]),
                LoadAverage15 = Convert.ToInt32(reader["LoadAverage15"])
            };
        }

        return null;
    }

    public async Task<List<SystemMetricsDto>> GetMetricsHistoryAsync(string serverName, int hoursBack = 24)
    {
        var metrics = new List<SystemMetricsDto>();
        
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetMetricsHistory", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", serverName);
        command.Parameters.AddWithValue("@HoursBack", hoursBack);
        await connection.OpenAsync();

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            metrics.Add(new SystemMetricsDto
            {
                CpuUsagePercent = Convert.ToDouble(reader["CpuUsagePercent"]),
                MemoryUsedMb = Convert.ToDouble(reader["MemoryUsedMb"]),
                MemoryTotalMb = Convert.ToDouble(reader["MemoryTotalMb"]),
                DiskUsedGb = Convert.ToDouble(reader["DiskUsedGb"]),
                DiskTotalGb = Convert.ToDouble(reader["DiskTotalGb"]),
                LoadAverage1 = Convert.ToInt32(reader["LoadAverage1"]),
                LoadAverage5 = Convert.ToInt32(reader["LoadAverage5"]),
                LoadAverage15 = Convert.ToInt32(reader["LoadAverage15"])
            });
        }

        return metrics;
    }

    public async Task CheckThresholdAlertsAsync(string serverName)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_CheckThresholdAlerts", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", serverName);
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<Alert>> GetActiveAlertsAsync(string? serverName = null)
    {
        var alerts = new List<Alert>();
        
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetActiveAlerts", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", (object?)serverName ?? DBNull.Value);
        await connection.OpenAsync();

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            alerts.Add(new Alert
            {
                Id = Convert.ToInt32(reader["Id"]),
                ServerId = reader["ServerId"] is DBNull ? null : Convert.ToInt32(reader["ServerId"]),
                Severity = reader["Severity"].ToString() ?? "",
                Title = reader["Title"].ToString() ?? "",
                Message = reader["Message"].ToString() ?? "",
                Source = reader["Source"] is DBNull ? null : reader["Source"].ToString(),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
            });
        }

        return alerts;
    }

    public async Task AcknowledgeAlertAsync(long alertId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_AcknowledgeAlert", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@AlertId", alertId);
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task ResolveAlertAsync(long alertId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_ResolveAlert", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@AlertId", alertId);
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<ServiceStatus>> GetServiceStatusAsync(string serverName, string? statusFilter = null)
    {
        var services = new List<ServiceStatus>();
        
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetServiceStatus", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@ServerName", serverName);
        command.Parameters.AddWithValue("@StatusFilter", (object?)statusFilter ?? DBNull.Value);
        await connection.OpenAsync();

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            services.Add(new ServiceStatus
            {
                ServiceName = reader["ServiceName"].ToString() ?? "",
                DisplayName = reader["DisplayName"].ToString() ?? "",
                Status = reader["Status"].ToString() ?? "",
                State = reader["State"].ToString() ?? "",
                StartedAt = reader["StartedAt"] is DBNull ? null : Convert.ToDateTime(reader["StartedAt"]),
                LastExitAt = reader["LastExitAt"] is DBNull ? null : Convert.ToDateTime(reader["LastExitAt"]),
                RestartCount = reader["RestartCount"] is DBNull ? null : Convert.ToInt32(reader["RestartCount"]),
                CollectedAt = Convert.ToDateTime(reader["CollectedAt"])
            });
        }

        return services;
    }
}
