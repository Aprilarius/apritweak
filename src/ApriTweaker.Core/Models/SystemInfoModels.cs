using System.Globalization;

namespace ApriTweaker.Core.Models;

public sealed record OsOverviewInfo(
    string OsName,
    string Version,
    string BuildFull,
    string Architecture,
    string ComputerName,
    string UserName,
    string InstallDate,
    string Uptime,
    string BootMode,
    string SecureBootStatus,
    string TpmStatus,
    string SystemEnclosure);

public sealed record CpuDetailInfo(
    string Name,
    string Manufacturer,
    string Socket,
    string Architecture,
    int PhysicalCores,
    int LogicalProcessors,
    int BaseClockMhz,
    int CurrentClockMhz,
    int L2CacheKb,
    int L3CacheKb,
    bool VirtualizationEnabled,
    int CurrentLoadPercent,
    double? AcpiTemperatureC)
{
    public string CoresDisplay => $"{PhysicalCores}C / {LogicalProcessors}T";
    public string ClockDisplay => CurrentClockMhz > 0
        ? $"{CurrentClockMhz} MHz (Base {BaseClockMhz} MHz)"
        : $"{BaseClockMhz} MHz";
    public string CacheDisplay => $"L2: {FormatKb(L2CacheKb)} · L3: {FormatKb(L3CacheKb)}";
    public string TempDisplay => AcpiTemperatureC.HasValue
        ? $"{AcpiTemperatureC.Value.ToString("F1", CultureInfo.InvariantCulture)} °C"
        : "—";

    private static string FormatKb(int kb) => kb >= 1024
        ? $"{(kb / 1024d).ToString("F1", CultureInfo.InvariantCulture)} MB"
        : $"{kb} KB";
}

public sealed record RamModuleInfo(
    string Slot,
    string Manufacturer,
    long CapacityBytes,
    string MemoryType,
    int SpeedMhz,
    string FormFactor,
    string VoltageDisplay,
    string PartNumber,
    string SerialNumber)
{
    public string CapacityDisplay => $"{(CapacityBytes / (1024d * 1024 * 1024)).ToString("F0", CultureInfo.InvariantCulture)} GB";
    public string SpeedDisplay => SpeedMhz > 0 ? $"{SpeedMhz} MT/s" : "—";
}

public sealed record RamSummaryInfo(
    long TotalBytes,
    long AvailableBytes,
    int UsedSlots,
    int TotalSlots,
    long MaxCapacityBytes,
    IReadOnlyList<RamModuleInfo> Modules)
{
    public long UsedBytes => Math.Max(0, TotalBytes - AvailableBytes);
    public double UsedPercent => TotalBytes > 0 ? Math.Round(UsedBytes * 100d / TotalBytes, 1) : 0d;
    public string ChannelMode => UsedSlots switch
    {
        <= 0 => "—",
        1 => "Single Channel",
        2 => "Dual Channel",
        4 => "Dual / Quad Channel",
        _ => $"{UsedSlots} Modules"
    };
    public string SummaryDisplay =>
        $"{(UsedBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} / {(TotalBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} GB ({UsedPercent.ToString("F1", CultureInfo.InvariantCulture)}%) · {ChannelMode}";
    public string SlotsDisplay => TotalSlots > 0
        ? $"{UsedSlots} / {TotalSlots}" + (MaxCapacityBytes > 0 ? $" (Max {(MaxCapacityBytes / (1024d * 1024 * 1024)).ToString("F0", CultureInfo.InvariantCulture)} GB)" : string.Empty)
        : $"{UsedSlots}";
}

public sealed record GpuDetailInfo(
    string Name,
    string Vendor,
    long VramBytes,
    string DriverVersion,
    string DriverDate,
    string VideoProcessor,
    string ResolutionDisplay,
    int RefreshRateHz)
{
    public string VramDisplay => VramBytes > 0
        ? $"{(VramBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} GB"
        : "Shared / —";
    public string ModeDisplay => RefreshRateHz > 0
        ? $"{ResolutionDisplay} @ {RefreshRateHz} Hz"
        : ResolutionDisplay;
}

public sealed record MonitorDetailInfo(
    string Name,
    string Manufacturer,
    string SerialNumber,
    int ManufactureYear,
    string Resolution);

public sealed record PhysicalDiskDetailInfo(
    int Index,
    string Model,
    string MediaType,
    string BusType,
    long SizeBytes,
    string FirmwareVersion,
    string SerialNumber,
    string HealthStatus,
    int? TemperatureC,
    int? WearPercent,
    long? PowerOnHours,
    long? ReadErrors,
    long? WriteErrors)
{
    public string SizeDisplay => SizeBytes >= 1024L * 1024 * 1024 * 1024
        ? $"{(SizeBytes / (1024d * 1024 * 1024 * 1024)).ToString("F2", CultureInfo.InvariantCulture)} TB"
        : $"{(SizeBytes / (1024d * 1024 * 1024)).ToString("F0", CultureInfo.InvariantCulture)} GB";
    public string InterfaceDisplay => $"{MediaType} · {BusType}";
    public string TempDisplay => TemperatureC.HasValue ? $"{TemperatureC.Value} °C" : "—";
    public string WearDisplay => !MediaType.Equals("SSD", StringComparison.OrdinalIgnoreCase)
        ? "—"
        : WearPercent.HasValue
            ? $"{Math.Clamp(100 - WearPercent.Value, 0, 100)}% (wear {WearPercent.Value}%)"
            : "—";
    public string HoursDisplay => PowerOnHours.HasValue ? $"{PowerOnHours.Value} h" : "—";
    public string ErrorsDisplay => (ReadErrors.HasValue || WriteErrors.HasValue)
        ? $"R:{ReadErrors ?? 0} / W:{WriteErrors ?? 0}"
        : "0 / 0";
}

public sealed record LogicalVolumeInfo(
    string DriveLetter,
    string Label,
    string FileSystem,
    long TotalBytes,
    long FreeBytes)
{
    public long UsedBytes => Math.Max(0, TotalBytes - FreeBytes);
    public double UsedPercent => TotalBytes > 0 ? Math.Round(UsedBytes * 100d / TotalBytes, 1) : 0d;
    public string SpaceDisplay =>
        $"{(UsedBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} / {(TotalBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} GB ({UsedPercent.ToString("F0", CultureInfo.InvariantCulture)}%)";
    public string FreeDisplay => $"{(FreeBytes / (1024d * 1024 * 1024)).ToString("F1", CultureInfo.InvariantCulture)} GB free";
}

public sealed record MotherboardBiosInfo(
    string BoardManufacturer,
    string BoardProduct,
    string BoardVersion,
    string BoardSerial,
    string BiosVendor,
    string BiosVersion,
    string BiosReleaseDate,
    string SmbiosVersion);

public sealed record NetworkAdapterDetailInfo(
    string Name,
    string Description,
    string Status,
    string LinkSpeed,
    string MacAddress,
    string Ipv4,
    string Ipv6,
    string Gateway,
    string DnsServers);

public sealed record PeripheralDeviceInfo(
    string Name,
    string Category,
    string Manufacturer,
    string Status,
    int ErrorCode)
{
    public bool HasError => ErrorCode != 0;
    public string StatusBadge => HasError ? $"ERR {ErrorCode}" : Status;
}

public sealed record HardwareSensorReading(
    string Id,
    string Group,
    string Name,
    double Value,
    string Unit,
    string Format = "F1");

public sealed record LiveSensorSnapshot(
    DateTimeOffset Timestamp,
    int CpuLoadPercent,
    double RamUsedGb,
    double RamTotalGb,
    double RamUsedPercent,
    double? AcpiTempC,
    IReadOnlyList<(string DiskName, int? TempC)> DiskTemperatures,
    IReadOnlyList<HardwareSensorReading>? Readings = null)
{
    public string TimeDisplay => Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    public string RamDisplay =>
        $"{RamUsedGb.ToString("F1", CultureInfo.InvariantCulture)} / {RamTotalGb.ToString("F1", CultureInfo.InvariantCulture)} GB ({RamUsedPercent.ToString("F1", CultureInfo.InvariantCulture)}%)";
    public string AcpiTempDisplay => AcpiTempC.HasValue
        ? $"{AcpiTempC.Value.ToString("F1", CultureInfo.InvariantCulture)} °C"
        : "—";
}

public sealed record FullSystemHardwareReport(
    DateTimeOffset CollectedAt,
    OsOverviewInfo Os,
    CpuDetailInfo Cpu,
    RamSummaryInfo Ram,
    IReadOnlyList<GpuDetailInfo> Gpus,
    IReadOnlyList<MonitorDetailInfo> Monitors,
    IReadOnlyList<PhysicalDiskDetailInfo> PhysicalDisks,
    IReadOnlyList<LogicalVolumeInfo> Volumes,
    MotherboardBiosInfo Motherboard,
    BatteryHealthReport Battery,
    IReadOnlyList<NetworkAdapterDetailInfo> NetworkAdapters,
    IReadOnlyList<PeripheralDeviceInfo> AudioDevices,
    IReadOnlyList<PeripheralDeviceInfo> ProblemDevices);
