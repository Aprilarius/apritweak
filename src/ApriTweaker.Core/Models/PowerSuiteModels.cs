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
    public string DateDisplay => DriverDate?.ToString("yyyy-MM-dd") ?? "—";
}

public sealed record CrashEventEntry(
    DateTimeOffset Timestamp,
    string LogName,
    string Level,
    int EventId,
    string ProviderName,
    string Message)
{
    public string TimestampDisplay => Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}

public sealed record MinidumpInfo(
    string FileName,
    string FullPath,
    DateTimeOffset CreatedAt,
    long SizeBytes)
{
    public string CreatedDisplay => CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string SizeDisplay => SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / (1024d * 1024d):F2} MB"
        : $"{Math.Max(1, SizeBytes / 1024d):F0} KB";
}
