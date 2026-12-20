using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;
using Xunit;

namespace ApriTweaker.Tests;

public sealed class SystemInfoServiceTests
{
    private sealed class StubBatteryService : IBatteryHealthService
    {
        public Task<BatteryHealthReport> GetBatteryHealthAsync(CancellationToken ct = default) =>
            Task.FromResult(new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0));
    }

    [Fact]
    public void MappingHelpers_MapSmbiosAndStorageCodesAccurately()
    {
        Assert.Equal("DDR4", SystemInfoService.MapMemoryType(26));
        Assert.Equal("DDR5", SystemInfoService.MapMemoryType(34));
        Assert.Equal("LPDDR5", SystemInfoService.MapMemoryType(35));
        Assert.Equal("SSD", SystemInfoService.MapStorageMediaType(4));
        Assert.Equal("HDD", SystemInfoService.MapStorageMediaType(3));
        Assert.Equal("NVMe", SystemInfoService.MapStorageBusType(17));
        Assert.Equal("SATA", SystemInfoService.MapStorageBusType(11));
        Assert.Equal("Healthy", SystemInfoService.MapHealthStatus(0));
        Assert.Equal("Warning", SystemInfoService.MapHealthStatus(1));
        Assert.Equal("Unhealthy", SystemInfoService.MapHealthStatus(2));
        Assert.Equal("ASUS", SystemInfoService.MapEdidManufacturer("AUS"));
        Assert.Equal("LG", SystemInfoService.MapEdidManufacturer("GSM"));
        Assert.Equal("Samsung", SystemInfoService.MapEdidManufacturer("SAM"));
        Assert.Equal("LGA 1700 (U3E1)", SystemInfoService.ResolveSocketDisplay("U3E1", "Intel(R) Core(TM) i5-14600K"));
        Assert.Equal("AM5", SystemInfoService.ResolveSocketDisplay("", "AMD Ryzen 7 7800X3D"));
    }

    [Fact]
    public void BuildReports_FormatsTextAndJsonCleanly()
    {
        var svc = new SystemInfoService(new StubBatteryService());
        var report = new FullSystemHardwareReport(
            CollectedAt: DateTimeOffset.UtcNow,
            Os: new OsOverviewInfo("Windows 11 Pro", "24H2", "26100.1", "X64", "TEST-PC", "Bahadur", "2026-01-01", "2h 15m", "UEFI", "Enabled", "TPM 2.0 (Ready)", "Desktop PC"),
            Cpu: new CpuDetailInfo("AMD Ryzen 7 7800X3D", "AuthenticAMD", "AM5", "X64", 8, 16, 4200, 5000, 8192, 98304, true, 12, 48.5),
            Ram: new RamSummaryInfo(32L * 1024 * 1024 * 1024, 16L * 1024 * 1024 * 1024, 2, 4, 128L * 1024 * 1024 * 1024,
                [new RamModuleInfo("DIMM_A2", "G.Skill", 16L * 1024 * 1024 * 1024, "DDR5", 6000, "DIMM", "1.35 V", "F5-6000", "SN01")]),
            Gpus: [new GpuDetailInfo("NVIDIA GeForce RTX 4080", "NVIDIA", 16L * 1024 * 1024 * 1024, "566.03", "2026-01-10", "AD103", "2560 × 1440", 165)],
            Monitors: [new MonitorDetailInfo("LG UltraGear", "GSM", "12345", 2025, "Active Display")],
            PhysicalDisks: [new PhysicalDiskDetailInfo(0, "Samsung 990 PRO 2TB", "SSD", "NVMe", 2000L * 1024 * 1024 * 1024, "4B2QJXD7", "S123", "Healthy", 38, 2, 540, 0, 0)],
            Volumes: [new LogicalVolumeInfo("C:", "System", "NTFS", 1000L * 1024 * 1024 * 1024, 600L * 1024 * 1024 * 1024)],
            Motherboard: new MotherboardBiosInfo("ASUS", "ROG STRIX B650E", "Rev 1.0", "MB01", "AMI", "3024", "2025-11-01", "3.5"),
            Battery: new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0),
            NetworkAdapters: [new NetworkAdapterDetailInfo("Ethernet", "Intel I225-V", "Up", "2.5 Gbps", "AA-BB-CC-DD-EE-FF", "192.168.1.10", "—", "192.168.1.1", "1.1.1.1")],
            AudioDevices: [new PeripheralDeviceInfo("Realtek Audio", "Audio", "Realtek", "OK", 0)],
            ProblemDevices: []);

        var txt = svc.BuildTextReport(report);
        Assert.Contains("AMD Ryzen 7 7800X3D", txt);
        Assert.Contains("Samsung 990 PRO 2TB", txt);
        Assert.Contains("38 °C", txt);
        Assert.Contains("98% (wear 2%)", txt);

        var json = svc.BuildJsonReport(report);
        Assert.Contains("\"BoardProduct\": \"ROG STRIX B650E\"", json);
    }
}
