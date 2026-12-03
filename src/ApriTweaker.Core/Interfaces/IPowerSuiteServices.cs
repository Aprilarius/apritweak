using ApriTweaker.Core.Models;

namespace ApriTweaker.Core.Interfaces;

public interface INetworkInspectorService
{
    Task<IReadOnlyList<NetworkPortEntry>> GetActivePortsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AdapterSummaryInfo>> GetAdapterSummariesAsync(CancellationToken ct = default);
    Task<(bool Success, string Output)> RunPingAsync(string host, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default);
    Task<(bool Success, string Output)> RunTracerouteAsync(string host, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default);
    Task<(bool Success, string Output)> TestTcpPortAsync(string host, int port, CancellationToken ct = default);
    Task<(bool Success, string Message)> ResetNetworkStackAsync(Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default);
}

public interface IFirewallRuleService
{
    Task<IReadOnlyList<AppFirewallRule>> GetManagedRulesAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> BlockApplicationAsync(string executablePath, CancellationToken ct = default);
    Task<(bool Success, string Message)> SetRuleEnabledAsync(string ruleName, bool enabled, CancellationToken ct = default);
    Task<(bool Success, string Message)> RemoveApplicationRulesAsync(string ruleName, CancellationToken ct = default);
}

public interface IScheduledTaskInspectorService
{
    Task<IReadOnlyList<ScheduledTaskItem>> GetTasksAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default);
}

public interface IDriverStoreService
{
    Task<IReadOnlyList<DriverPackageInfo>> GetThirdPartyDriversAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> DeleteDriverAsync(string publishedName, CancellationToken ct = default);
    Task<(bool Success, string Message)> ExportAllDriversAsync(string targetDirectory, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default);
}

public interface ICrashDiagnosticsService
{
    Task<IReadOnlyList<CrashEventEntry>> GetRecentCrashEventsAsync(int maxCount = 50, CancellationToken ct = default);
    Task<IReadOnlyList<MinidumpInfo>> GetMinidumpsAsync(CancellationToken ct = default);
    string BuildDiagnosticReportText(IEnumerable<CrashEventEntry> events, IEnumerable<MinidumpInfo> dumps);
}
