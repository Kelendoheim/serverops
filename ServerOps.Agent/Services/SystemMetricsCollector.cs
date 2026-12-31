using System.Diagnostics;
using ServerOps.Shared.Models;

namespace ServerOps.Agent.Services;

public interface ISystemMetricsCollector
{
    Task<SystemMetricsDto> CollectAsync();
    Task<List<ServiceStatusDto>> CollectServiceStatusAsync();
    Task<List<SecurityAuditDto>> CollectSecurityAuditsAsync();
}

public class LinuxSystemMetricsCollector : ISystemMetricsCollector
{
    public async Task<SystemMetricsDto> CollectAsync()
    {
        var metrics = new SystemMetricsDto();

        // CPU usage (read /proc/stat twice with delay)
        metrics.CpuUsagePercent = await GetCpuUsageAsync();

        // Memory (read /proc/meminfo)
        var memInfo = await File.ReadAllLinesAsync("/proc/meminfo");
        foreach (var line in memInfo)
        {
            // Values look like "MemTotal:  8126088 kB" - parse the numeric token
            // before the unit so the "kB" suffix doesn't break decimal parsing.
            var parts = line.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            var valueToken = parts[1].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrEmpty(valueToken)) continue;

            if (line.StartsWith("MemTotal:") && decimal.TryParse(valueToken, out var memTotalKb))
            {
                metrics.MemoryTotalMb = (double)(memTotalKb / 1024);
            }
            else if (line.StartsWith("MemAvailable:") && decimal.TryParse(valueToken, out var memAvailKb))
            {
                metrics.MemoryUsedMb = metrics.MemoryTotalMb - (double)(memAvailKb / 1024);
            }
        }

        // Disk usage (df command)
        var diskOutput = await RunCommandAsync("df", "/");
        if (diskOutput != null)
        {
            var lines = diskOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length > 1)
            {
                var parts = lines[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4)
                {
                    if (decimal.TryParse(parts[1], out var totalKb))
                        metrics.DiskTotalGb = (double)(totalKb / 1024 / 1024);
                    if (decimal.TryParse(parts[2], out var usedKb))
                        metrics.DiskUsedGb = (double)(usedKb / 1024 / 1024);
                }
            }
        }

        // Network (read /proc/net/dev)
        var netDev = await File.ReadAllLinesAsync("/proc/net/dev");
        foreach (var line in netDev.Skip(2)) // Skip headers
        {
            var parts = line.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2)
            {
                var iface = parts[0].Trim();
                if (iface.StartsWith("lo")) continue; // Skip loopback
                
                var fields = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length >= 9)
                {
                    if (ulong.TryParse(fields[0], out var rxBytes))
                        metrics.NetworkBytesReceived += rxBytes;
                    if (ulong.TryParse(fields[8], out var txBytes))
                        metrics.NetworkBytesSent += txBytes;
                }
            }
        }

        // Uptime and load average
        var uptimeContent = await File.ReadAllTextAsync("/proc/uptime");
        if (double.TryParse(uptimeContent.Split(' ')[0], out var uptime))
            metrics.UptimeSeconds = uptime;

        var loadAvg = await File.ReadAllTextAsync("/proc/loadavg");
        var loadParts = loadAvg.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (loadParts.Length >= 3)
        {
            if (int.TryParse(loadParts[0].Split('.')[0], out var load1))
                metrics.LoadAverage1 = load1;
            if (int.TryParse(loadParts[1].Split('.')[0], out var load5))
                metrics.LoadAverage5 = load5;
            if (int.TryParse(loadParts[2].Split('.')[0], out var load15))
                metrics.LoadAverage15 = load15;
        }

        return metrics;
    }

    public async Task<List<ServiceStatusDto>> CollectServiceStatusAsync()
    {
        var services = new List<ServiceStatusDto>();

        // Get list of services
        var serviceList = await RunCommandAsync("systemctl", "list-units", "--type=service", "--no-pager", "--plain");
        if (serviceList == null) return services;

        var lines = serviceList.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines.Skip(1)) // Skip header
        {
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 5)
            {
                var serviceName = parts[0].TrimEnd('.');
                var load = parts[1];
                var active = parts[2];
                var sub = parts[3];
                var description = string.Join(" ", parts.Skip(4));

                services.Add(new ServiceStatusDto
                {
                    ServiceName = serviceName,
                    DisplayName = description,
                    Status = active,
                    State = sub,
                    StartedAt = null, // Could parse from systemctl show
                    LastExitAt = null,
                    RestartCount = null
                });
            }
        }

        return services;
    }

    public async Task<List<SecurityAuditDto>> CollectSecurityAuditsAsync()
    {
        var audits = new List<SecurityAuditDto>();

        // Check fail2ban status
        var fail2banStatus = await RunCommandAsync("systemctl", "is-active", "fail2ban");
        audits.Add(new SecurityAuditDto
        {
            CheckName = "Fail2Ban Status",
            Category = "security",
            Status = fail2banStatus?.Trim() == "active" ? "pass" : "fail",
            Details = $"Fail2Ban service is {fail2banStatus?.Trim() ?? "unknown"}"
        });

        // Check UFW status
        var ufwStatus = await RunCommandAsync("sudo", "ufw", "status");
        audits.Add(new SecurityAuditDto
        {
            CheckName = "UFW Firewall Status",
            Category = "firewall",
            Status = ufwStatus?.Contains("Status: active") == true ? "pass" : "warning",
            Details = ufwStatus?.Split('\n').FirstOrDefault() ?? "Unable to check UFW status"
        });

        // Check for pending security updates
        var updates = await RunCommandAsync("apt", "list", "--upgradable");
        var updateCount = updates?.Split('\n').Count(l => l.Contains("security")) ?? 0;
        audits.Add(new SecurityAuditDto
        {
            CheckName = "Security Updates",
            Category = "updates",
            Status = updateCount == 0 ? "pass" : "warning",
            Details = $"{updateCount} security updates available"
        });

        return audits;
    }

    private async Task<double> GetCpuUsageAsync()
    {
        // Read /proc/stat twice with a delay
        var stat1 = await File.ReadAllLinesAsync("/proc/stat");
        var cpu1 = stat1.FirstOrDefault(l => l.StartsWith("cpu "))?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        await Task.Delay(1000);
        
        var stat2 = await File.ReadAllLinesAsync("/proc/stat");
        var cpu2 = stat2.FirstOrDefault(l => l.StartsWith("cpu "))?.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (cpu1 == null || cpu2 == null || cpu1.Length < 8 || cpu2.Length < 8)
            return 0;

        var idle1 = long.Parse(cpu1[4]) + long.Parse(cpu1[5]);
        var idle2 = long.Parse(cpu2[4]) + long.Parse(cpu2[5]);
        var total1 = cpu1.Skip(1).Take(7).Sum(long.Parse);
        var total2 = cpu2.Skip(1).Take(7).Sum(long.Parse);

        var totalDiff = total2 - total1;
        var idleDiff = idle2 - idle1;

        if (totalDiff == 0) return 0;

        return Math.Round((1.0 - (double)idleDiff / totalDiff) * 100, 2);
    }

    private async Task<string?> RunCommandAsync(string command, params string[] args)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var arg in args)
                startInfo.ArgumentList.Add(arg);

            using var process = Process.Start(startInfo);
            if (process == null) return null;

            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            return process.ExitCode == 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }
}
