using ServerOps.Agent;
using ServerOps.Agent.Services;

var builder = Host.CreateApplicationBuilder(args);

// Register services
builder.Services.AddSingleton<ISystemMetricsCollector, LinuxSystemMetricsCollector>();
builder.Services.AddHttpClient();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
