using System.Globalization;

namespace ApriTweaker.Core.Models;

public sealed record NetworkPortEntry(
    string Protocol,
    string LocalAddress,
    int LocalPort,
    string RemoteAddress,
    int RemotePort,
    string State,
    int ProcessId,
    string ProcessName,
    string? ExecutablePath)
{
    public string LocalEndpoint => $"{LocalAddress}:{LocalPort}";
    public string RemoteEndpoint => string.IsNullOrWhiteSpace(RemoteAddress) || RemoteAddress == "*"
        ? "—"
        : $"{RemoteAddress}:{RemotePort}";
}

public sealed record AppFirewallRule(
    string RuleName,
    string DisplayName,
    string ProgramPath,
    string Direction,
    bool Enabled);

public sealed record AdapterSummaryInfo(
    string Name,
    string Description,
    string Status,
    string Ipv4Address,
    string Gateway,
    string MacAddress,
    string DnsServers);

public sealed record ScheduledTaskItem(
    string TaskPath,
    string TaskName,
    string State,
    bool IsEnabled,
    string Author,
    bool IsTelemetryOrThirdParty,
    bool IsProtectedSystemTask)
{
    public string FullPath => $"{TaskPath}{TaskName}";
}

public sealed record DriverPackageInfo(
    string PublishedName,
    string OriginalName,
    string ProviderName,
    string ClassName,
    string DriverVersion,
    DateOnly? DriverDate,
    bool IsOutdatedDuplicate)
{
    public string DateDisplay => DriverDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "—";
}

public sealed record CrashEventEntry(
    DateTimeOffset Timestamp,
    string LogName,
    string Level,
    int EventId,
    string ProviderName,
    string Message)
{
    public string TimestampDisplay => Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}

public sealed record MinidumpInfo(
    string FileName,
    string FullPath,
    DateTimeOffset CreatedAt,
    long SizeBytes)
{
    public string CreatedDisplay => CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    public string SizeDisplay => SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / (1024d * 1024d):F2} MB"
        : $"{Math.Max(1, SizeBytes / 1024d):F0} KB";
}

public sealed record WingetUpgradeItem(
    string Id,
    string Name,
    string CurrentVersion,
    string AvailableVersion,
    string Source = "winget")
{
    public string VersionTransition => $"{CurrentVersion} → {AvailableVersion}";
}

public sealed record RegistryLockItem(
    string Id,
    string TitleRu,
    string TitleEn,
    ApriTweaker.Core.Enums.RegistryHiveKind Hive,
    string SubKey,
    string ValueName,
    bool IsLocked);

public sealed record ContextMenuEntry(
    string Name,
    string Scope,
    string Kind,
    ApriTweaker.Core.Enums.RegistryHiveKind Hive,
    string RegistryPath,
    string ClsidOrCommand,
    bool IsEnabled)
{
    public string StatusBadge => IsEnabled ? "ON" : "OFF";
}

public sealed record DiskFolderEntry(
    string FullPath,
    string Name,
    long SizeBytes,
    double PercentOfRoot,
    int FileCount)
{
    public string SizeDisplay => SizeBytes >= 1024L * 1024 * 1024
        ? $"{SizeBytes / (1024d * 1024 * 1024):F2} GB"
        : SizeBytes >= 1024L * 1024
            ? $"{SizeBytes / (1024d * 1024):F1} MB"
            : $"{Math.Max(1, SizeBytes / 1024d):F0} KB";
}

public sealed record BatteryHealthReport(
    bool HasBattery,
    string DeviceName,
    int DesignCapacityMwh,
    int FullChargeCapacityMwh,
    double WearPercent,
    int CycleCount)
{
    public double HealthPercent => HasBattery ? Math.Clamp(100d - WearPercent, 0d, 100d) : 0d;
}

public sealed record PciMsiDevice(
    string DeviceName,
    string Category,
    string InstanceId,
    string RegistrySubKey,
    bool MsiSupported)
{
    public string MsiStatusLabel => MsiSupported ? "MSI: ON" : "MSI: OFF";
}
