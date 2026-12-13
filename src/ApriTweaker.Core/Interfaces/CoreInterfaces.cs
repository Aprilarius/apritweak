using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Core.Interfaces;

public sealed record RegistryReadResult(bool Exists, RegistryDataType? DataType, object? Value);

public interface IRegistryAccessor
{
    RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName);
    void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value);
    void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName);
}

public interface IServiceAccessor
{
    bool Exists(string serviceName);
    ServiceStartModeValue? GetStartMode(string serviceName);
    void SetStartMode(string serviceName, ServiceStartModeValue startMode);

    Task SetStartModeAsync(string serviceName, ServiceStartModeValue startMode, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        SetStartMode(serviceName, startMode);
        return Task.CompletedTask;
    }
}

public interface IScheduledTaskAccessor
{
    Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default);
    Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default);
}

public interface ICommandRunner
{
    Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
        string command,
        bool usePowerShell = true,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default);

    Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(
        string executable,
        IEnumerable<string> arguments,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        if (executable.IndexOfAny(['\0', '\r', '\n', '&', '|', ';', '<', '>', '`', '$']) >= 0)
        {
            throw new ArgumentException($"Unsafe characters in executable path: {executable}", nameof(executable));
        }

        var argList = new List<string>();
        foreach (var arg in arguments)
        {
            if (arg.IndexOfAny(['\0', '\r', '\n', '&', '|', '<', '>', '^', '%', ';', '(', ')']) >= 0)
            {
                throw new ArgumentException("Argument contains invalid or unsafe shell characters.", nameof(arguments));
            }
            argList.Add(arg.IndexOfAny([' ', '\t', '"']) >= 0 ? $"\"{arg.Replace("\"", "\\\"")}\"" : arg);
        }

        return RunAsync($"{executable} {string.Join(" ", argList)}".Trim(), usePowerShell: false, onOutput, ct);
    }
}

public interface IBackupStore
{
    Task<TweakBackupRecord?> GetBackupAsync(string tweakId, CancellationToken ct = default);
    Task<IReadOnlyList<TweakBackupRecord>> GetAllBackupsAsync(CancellationToken ct = default);
    Task SaveBaselineIfMissingAsync(TweakBackupRecord record, CancellationToken ct = default);
    Task RemoveBackupAsync(string tweakId, CancellationToken ct = default);
}

public interface IAuditLogger
{
    Task LogAsync(AuditLogEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogEntry>> GetEntriesAsync(int maxCount = 500, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}

public interface ITweakEngine
{
    int CurrentOsBuild { get; }
    Task<TweakStatusSnapshot> DetectStateAsync(TweakDefinition tweak, CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, TweakStatusSnapshot>> DetectAllAsync(
        IEnumerable<TweakDefinition> tweaks,
        CancellationToken ct = default);
    Task<TweakExecutionResult> ApplyAsync(TweakDefinition tweak, CancellationToken ct = default);
    Task<TweakExecutionResult> ApplyAsTrustedInstallerAsync(TweakDefinition tweak, CancellationToken ct = default);
    Task<TweakExecutionResult> ApplyWithValueAsync(TweakDefinition tweak, object customPrimaryValue, CancellationToken ct = default);
    Task<object?> ReadPrimaryValueAsync(TweakDefinition tweak, CancellationToken ct = default);
    Task<TweakExecutionResult> RevertAsync(TweakDefinition tweak, CancellationToken ct = default);
    Task<IReadOnlyList<TweakExecutionResult>> ApplyBatchAsync(
        IEnumerable<TweakDefinition> tweaks,
        IProgress<(int Completed, int Total, string CurrentTitle)>? progress = null,
        CancellationToken ct = default);
    Task<IReadOnlyList<TweakExecutionResult>> RevertAllBackedUpAsync(
        IEnumerable<TweakDefinition> catalog,
        IProgress<(int Completed, int Total, string CurrentTitle)>? progress = null,
        CancellationToken ct = default);
    Task<TweakExecutionResult> RevertOrphanBackupAsync(TweakBackupRecord backup, CancellationToken ct = default);
}

public interface IProfileService
{
    Task ExportAsync(string filePath, TweakProfile profile, CancellationToken ct = default);
    Task<TweakProfile> ImportAsync(string filePath, CancellationToken ct = default);
}

public interface IRestorePointService
{
    Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default);
}

public interface ISystemDiagnosticsService
{
    Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default);
}

public interface IComponentRestartService
{
    Task<IReadOnlyList<string>> RestartForTweaksAsync(IEnumerable<TweakDefinition> tweaks, CancellationToken ct = default);
}

public interface IDesiredStateStore
{
    Task<IReadOnlySet<string>> GetDesiredIdsAsync(CancellationToken ct = default);
    Task MarkAppliedAsync(string tweakId, CancellationToken ct = default);
    Task UnmarkAsync(string tweakId, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}

public interface ITrustedInstallerRunner
{
    bool IsAvailable { get; }
    Task<(int ExitCode, string StdOut, string StdErr)> RunCommandAsync(
        string command,
        bool usePowerShell = true,
        CancellationToken ct = default);
}

public sealed record AppReleaseInfo(
    string LatestVersion,
    bool IsUpdateAvailable,
    string ReleaseUrl,
    string ReleaseNotes,
    DateTimeOffset? PublishedAt);

public interface IUpdateCheckService
{
    Task<AppReleaseInfo> CheckLatestReleaseAsync(string currentVersion, CancellationToken ct = default);
}

public interface ISystemRepairService
{
    IReadOnlyList<RegistryLockItem> InspectPolicyLocks();
    (int UnlockedCount, string Summary) UnlockAllPolicyLocks();
    (bool Success, string Message) UnlockPolicyLock(string lockId);
    Task<(bool Success, string Message)> RebuildIconAndThumbnailCacheAsync(Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default);
}

public interface IContextMenuService
{
    Task<IReadOnlyList<ContextMenuEntry>> GetEntriesAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> SetEntryEnabledAsync(ContextMenuEntry entry, bool enabled, CancellationToken ct = default);
}

public interface IDiskAnalyzerService
{
    Task<IReadOnlyList<DiskFolderEntry>> AnalyzeTopFoldersAsync(string rootPath, int maxResults = 25, CancellationToken ct = default);
}

public interface IBatteryHealthService
{
    Task<BatteryHealthReport> GetBatteryHealthAsync(CancellationToken ct = default);
}

public interface IMsiModeService
{
    Task<IReadOnlyList<PciMsiDevice>> GetPciDevicesAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> SetMsiSupportedAsync(PciMsiDevice device, bool enable, CancellationToken ct = default);
}

public interface ISelfUpdateService
{
    Task<(bool Success, string Message)> DownloadVerifyAndApplyAsync(string downloadUrl, string expectedSha256, CancellationToken ct = default);
}
