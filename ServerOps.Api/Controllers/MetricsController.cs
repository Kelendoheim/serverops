using Microsoft.AspNetCore.Mvc;
using ServerOps.Api.Services;
using ServerOps.Shared.Models;

namespace ServerOps.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetricsController : ControllerBase
{
    private readonly IDatabaseService _database;
    private readonly ILogger<MetricsController> _logger;

    public MetricsController(IDatabaseService database, ILogger<MetricsController> logger)
    {
        _database = database;
        _logger = logger;
    }

    [HttpPost("submit")]
    public async Task<IActionResult> SubmitMetrics([FromBody] MetricsSubmission submission)
    {
        try
        {
            // Register server if new
            await _database.RegisterServerAsync(
                submission.ServerName,
                Environment.MachineName,
                "unknown"
            );

            // Insert system metrics if provided
            if (submission.SystemMetrics != null)
            {
                await _database.InsertSystemMetricsAsync(submission.ServerName, submission.SystemMetrics);
                
                // Check thresholds and generate alerts
                await _database.CheckThresholdAlertsAsync(submission.ServerName);
            }

            _logger.LogInformation("Received metrics submission from {ServerName}", submission.ServerName);
            return Ok(new { success = true, message = "Metrics received" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing metrics submission from {ServerName}", submission.ServerName);
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }

    [HttpGet("latest/{serverName}")]
    public async Task<IActionResult> GetLatestMetrics(string serverName)
    {
        var metrics = await _database.GetLatestMetricsAsync(serverName);
        if (metrics == null)
            return NotFound(new { error = $"No metrics found for server {serverName}" });

        return Ok(metrics);
    }

    [HttpGet("history/{serverName}")]
    public async Task<IActionResult> GetMetricsHistory(string serverName, [FromQuery] int hoursBack = 24)
    {
        var metrics = await _database.GetMetricsHistoryAsync(serverName, hoursBack);
        return Ok(metrics);
    }
}

[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IDatabaseService _database;

    public AlertsController(IDatabaseService database)
    {
        _database = database;
    }

    [HttpGet]
    public async Task<IActionResult> GetActiveAlerts([FromQuery] string? serverName = null)
    {
        var alerts = await _database.GetActiveAlertsAsync(serverName);
        return Ok(alerts);
    }

    [HttpPost("{alertId}/acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(long alertId)
    {
        await _database.AcknowledgeAlertAsync(alertId);
        return Ok(new { success = true });
    }

    [HttpPost("{alertId}/resolve")]
    public async Task<IActionResult> ResolveAlert(long alertId)
    {
        await _database.ResolveAlertAsync(alertId);
        return Ok(new { success = true });
    }
}

[ApiController]
[Route("api/[controller]")]
public class ServicesController : ControllerBase
{
    private readonly IDatabaseService _database;

    public ServicesController(IDatabaseService database)
    {
        _database = database;
    }

    [HttpGet("{serverName}")]
    public async Task<IActionResult> GetServiceStatus(string serverName, [FromQuery] string? statusFilter = null)
    {
        var services = await _database.GetServiceStatusAsync(serverName, statusFilter);
        return Ok(services);
    }
}
