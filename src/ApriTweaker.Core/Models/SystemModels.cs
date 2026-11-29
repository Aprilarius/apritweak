namespace ApriTweaker.Core.Models;

public sealed record SystemSnapshot
{
    public string OsName { get; init; } = "Windows";
    public string OsVersion { get; init; } = string.Empty;
    public int BuildNumber { get; init; }
    public string MachineName { get; init; } = Environment.MachineName;
    public string UserName { get; init; } = Environment.UserName;
    public string CpuName { get; init; } = "Unknown CPU";
    public int CpuCores { get; init; }
    public double TotalRamGb { get; init; }
    public double AvailableRamGb { get; init; }
    public double RamUsagePercent { get; init; }
    public string GpuName { get; init; } = "Unknown GPU";
    public string SystemDriveSummary { get; init; } = string.Empty;
    public double SystemDriveUsagePercent { get; init; }
    public TimeSpan Uptime { get; init; }
    public bool IsElevated { get; init; }
    public bool SystemRestoreAvailable { get; init; }

    public string UptimeDisplay => Uptime.TotalDays >= 1
        ? $"{(int)Uptime.TotalDays} д {Uptime.Hours} ч"
        : $"{(int)Uptime.TotalHours} ч {Uptime.Minutes} м";
}

public sealed record AppXPackageInfo(
    string Name,
    string PackageFullName,
    string Publisher,
    string Version,
    bool IsCritical,
    string FriendlyCategory);

public sealed record DnsProviderInfo(
    string Id,
    string Name,
    string Description,
    string PrimaryIpv4,
    string SecondaryIpv4,
    string PrimaryIpv6,
    string SecondaryIpv6,
    bool BlocksAdsOrMalware);

public sealed record DnsBenchmarkResult(
    DnsProviderInfo Provider,
    long? LatencyMs,
    bool Reachable);

public sealed record NetworkAdapterDnsInfo(
    string InterfaceAlias,
    string InterfaceDescription,
    IReadOnlyList<string> CurrentDnsServers,
    bool IsDhcp);

public sealed record WindowsFeatureInfo(
    string FeatureName,
    string DisplayName,
    string Description,
    bool IsEnabled,
    bool RestartRequired);

public sealed record WingetAppInfo(
    string Id,
    string Name,
    string Category,
    string Description,
    bool IsInstalled = false);

public sealed record CommandOutputLine(
    string Text,
    bool IsError);

public sealed record StartupEntryInfo(
    string Name,
    string Command,
    string ScopeLabel,
    ApriTweaker.Core.Enums.RegistryHiveKind Hive,
    bool IsEnabled,
    ApriTweaker.Core.Enums.RegistryBitness View = ApriTweaker.Core.Enums.RegistryBitness.Registry64);

public sealed record CleanupTargetInfo(
    string Id,
    string Title,
    string Description,
    string PathDisplay,
    long SizeBytes,
    int FileCount);

public sealed record WindowsServiceItemInfo(
    string ServiceName,
    string DisplayName,
    string StatusLabel,
    bool IsRunning,
    ApriTweaker.Core.Enums.ServiceStartModeValue StartMode);

public sealed record PowerPlanInfo(
    string Guid,
    string Name,
    bool IsActive);

public sealed record InstalledWin32AppInfo(
    string DisplayName,
    string Publisher,
    string Version,
    string UninstallCommand,
    string ScopeLabel);
