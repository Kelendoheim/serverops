using ServerOps.Agent.Services;
using ServerOps.Shared.Models;

namespace ServerOps.Agent;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly ISystemMetricsCollector _collector;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly string _serverName;
    private readonly string _apiUrl;
    private readonly int _collectionInterval;

    public Worker(
        ILogger<Worker> logger,
        ISystemMetricsCollector collector,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _logger = logger;
        _collector = collector;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        
        _serverName = configuration["ServerOps:ServerName"] ?? Environment.MachineName;
        _apiUrl = configuration["ServerOps:ApiUrl"] ?? "http://localhost:5000";
        _collectionInterval = int.Parse(configuration["ServerOps:CollectionInterval"] ?? "60");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ServerOps Agent starting for server {ServerName}", _serverName);
        _logger.LogInformation("API URL: {ApiUrl}", _apiUrl);
        _logger.LogInformation("Collection interval: {Interval}s", _collectionInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CollectAndSendMetricsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error collecting metrics");
            }

            await Task.Delay(TimeSpan.FromSeconds(_collectionInterval), stoppingToken);
        }
    }

    private async Task CollectAndSendMetricsAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Collecting metrics from {ServerName}", _serverName);

        var submission = new MetricsSubmission
        {
            ServerName = _serverName,
            SystemMetrics = await _collector.CollectAsync(),
            Services = await _collector.CollectServiceStatusAsync(),
            SecurityAudits = await _collector.CollectSecurityAuditsAsync()
        };

        await SendMetricsAsync(submission, cancellationToken);
        
        _logger.LogDebug("Metrics sent successfully");
    }

    private async Task SendMetricsAsync(MetricsSubmission submission, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(30);

        var json = System.Text.Json.JsonSerializer.Serialize(submission);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync($"{_apiUrl}/api/metrics/submit", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Failed to send metrics: {StatusCode} - {ErrorBody}", 
                response.StatusCode, errorBody);
        }
    }
}
