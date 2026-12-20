using System.Globalization;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using Microsoft.Win32;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Driver-free HWiNFO + CrystalDiskInfo style hardware & OS inspector using native Windows APIs
/// (WMI CIMv2, root\WMI, root\Microsoft\Windows\Storage, 64-bit Registry, DriveInfo, NetworkInterface).
/// 100% compatible with both Standalone and Microsoft Store Edition.
/// </summary>
public sealed class SystemInfoService : ISystemInfoService
{
    private readonly IBatteryHealthService _batteryService;
    private int _cachedBaseCpuClockMhz;
    private long _lastNetRxBytes;
    private long _lastNetTxBytes;
    private DateTimeOffset _lastNetSampleAt;

    private static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true
    };

    public SystemInfoService(IBatteryHealthService batteryService)
    {
        _batteryService = batteryService;
    }

    public async Task<FullSystemHardwareReport> CollectFullReportAsync(CancellationToken ct = default)
    {
        var batteryTask = _batteryService.GetBatteryHealthAsync(ct);

        var hardwareTask = Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var os = CollectOsOverview();
            ct.ThrowIfCancellationRequested();
            var cpu = CollectCpuInfo();
            ct.ThrowIfCancellationRequested();
            var ram = CollectRamInfo();
            ct.ThrowIfCancellationRequested();
            var gpus = CollectGpus();
            var monitors = CollectMonitors();
            ct.ThrowIfCancellationRequested();
            var disks = CollectPhysicalDisks();
            var volumes = CollectLogicalVolumes();
            ct.ThrowIfCancellationRequested();
            var board = CollectMotherboardBios();
            var nics = CollectNetworkAdapters();
            var audio = CollectAudioDevices();
            var problems = CollectProblemDevices();
            return (os, cpu, ram, gpus, monitors, disks, volumes, board, nics, audio, problems);
        }, ct);

        await Task.WhenAll(batteryTask, hardwareTask).ConfigureAwait(false);
        var h = await hardwareTask.ConfigureAwait(false);
        var battery = await batteryTask.ConfigureAwait(false);

        return new FullSystemHardwareReport(
            CollectedAt: DateTimeOffset.Now,
            Os: h.os,
            Cpu: h.cpu,
            Ram: h.ram,
            Gpus: h.gpus,
            Monitors: h.monitors,
            PhysicalDisks: h.disks,
            Volumes: h.volumes,
            Motherboard: h.board,
            Battery: battery,
            NetworkAdapters: h.nics,
            AudioDevices: h.audio,
            ProblemDevices: h.problems);
    }

    public Task<LiveSensorSnapshot> ReadLiveSensorsAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var readings = new List<HardwareSensorReading>(24);

            // 1. CPU Load & Live Turbo Clock (fast PerfFormattedData)
            var cpuLoad = 0;
            var cpuClockMhz = 0;
            if (_cachedBaseCpuClockMhz <= 0)
            {
                try
                {
                    using var s = new ManagementObjectSearcher("SELECT MaxClockSpeed FROM Win32_Processor");
                    foreach (ManagementObject o in s.Get())
                    {
                        using (o) { _cachedBaseCpuClockMhz = ReadInt(o, "MaxClockSpeed"); break; }
                    }
                }
                catch { }
            }

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT PercentProcessorTime, PercentProcessorPerformance FROM Win32_PerfFormattedData_Counters_ProcessorInformation WHERE Name='_Total'");
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                    {
                        cpuLoad = Math.Clamp(ReadInt(obj, "PercentProcessorTime"), 0, 100);
                        var perfPct = ReadInt(obj, "PercentProcessorPerformance");
                        if (perfPct > 0 && _cachedBaseCpuClockMhz > 0)
                            cpuClockMhz = (int)Math.Round(_cachedBaseCpuClockMhz * (perfPct / 100.0));
                        break;
                    }
                }
            }
            catch { }

            readings.Add(new("cpu.load", "CPU", "Total CPU Utilization", cpuLoad, "%", "F0"));
            if (cpuClockMhz > 0)
                readings.Add(new("cpu.clock", "CPU", "Effective Clock (Turbo)", cpuClockMhz, "MHz", "F0"));

            var acpiTemp = ReadAcpiTemperatureC();
            if (acpiTemp.HasValue)
                readings.Add(new("cpu.acpi_temp", "CPU", "ACPI Thermal Zone", acpiTemp.Value, "°C", "F1"));

            // 2. Memory (RAM)
            var (totalRam, availRam) = ReadOsMemoryBytes();
            var usedRam = Math.Max(0, totalRam - availRam);
            var totalGb = totalRam / (1024d * 1024 * 1024);
            var usedGb = usedRam / (1024d * 1024 * 1024);
            var freeGb = availRam / (1024d * 1024 * 1024);
            var ramPct = totalRam > 0 ? Math.Round(usedRam * 100d / totalRam, 1) : 0d;

            readings.Add(new("ram.load", "Memory", "Memory Load", ramPct, "%", "F1"));
            readings.Add(new("ram.used", "Memory", "Memory Used", usedGb, "GB", "F2"));
            readings.Add(new("ram.free", "Memory", "Memory Available", freeGb, "GB", "F2"));

            // 3. GPU Dedicated & Shared VRAM + 3D Engine Utilization (Driver-free Windows WDDM counters)
            try
            {
                long maxDed = 0, maxShared = 0;
                using var memSearcher = new ManagementObjectSearcher("SELECT DedicatedUsage, SharedUsage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUAdapterMemory");
                foreach (ManagementObject obj in memSearcher.Get())
                {
                    using (obj)
                    {
                        var ded = ReadLong(obj, "DedicatedUsage");
                        var sh = ReadLong(obj, "SharedUsage");
                        if (ded > maxDed) maxDed = ded;
                        if (sh > maxShared) maxShared = sh;
                    }
                }
                if (maxDed > 0)
                    readings.Add(new("gpu.vram_used", "GPU", "Dedicated VRAM Used", maxDed / (1024d * 1024 * 1024), "GB", "F2"));
                if (maxShared > 0)
                    readings.Add(new("gpu.shared_used", "GPU", "Shared GPU Memory Used", maxShared / (1024d * 1024), "MB", "F0"));
            }
            catch { }

            try
            {
                double gpu3d = 0;
                using var engSearcher = new ManagementObjectSearcher("SELECT Name, UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine");
                foreach (ManagementObject obj in engSearcher.Get())
                {
                    using (obj)
                    {
                        var n = obj["Name"]?.ToString() ?? string.Empty;
                        if (n.Contains("engtype_3D", StringComparison.OrdinalIgnoreCase))
                        {
                            gpu3d += ReadInt(obj, "UtilizationPercentage");
                        }
                    }
                }
                readings.Add(new("gpu.load_3d", "GPU", "GPU 3D Engine Load", Math.Clamp(gpu3d, 0, 100), "%", "F0"));
            }
            catch { }

            // 4. Storage Temperatures (NVMe SMART Log + SATA/Storage Reliability) & Disk Activity
            var diskTemps = ReadDiskTemperatures();
            foreach (var (diskName, tempC) in diskTemps)
            {
                if (tempC.HasValue)
                {
                    readings.Add(new($"disk.temp.{diskName}", "Storage", $"{diskName} · Temperature", tempC.Value, "°C", "F0"));
                }
            }

            try
            {
                using var diskPerf = new ManagementObjectSearcher("SELECT Name, PercentDiskTime, DiskReadBytesPersec, DiskWriteBytesPersec FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk WHERE Name <> '_Total'");
                foreach (ManagementObject obj in diskPerf.Get())
                {
                    using (obj)
                    {
                        var name = (obj["Name"]?.ToString() ?? string.Empty).Trim();
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        var active = Math.Clamp(ReadInt(obj, "PercentDiskTime"), 0, 100);
                        var readMb = ReadLong(obj, "DiskReadBytesPersec") / (1024d * 1024);
                        var writeMb = ReadLong(obj, "DiskWriteBytesPersec") / (1024d * 1024);
                        readings.Add(new($"disk.active.{name}", "Storage", $"Disk {name} · Active Time", active, "%", "F0"));
                        readings.Add(new($"disk.read.{name}", "Storage", $"Disk {name} · Read Speed", readMb, "MB/s", "F2"));
                        readings.Add(new($"disk.write.{name}", "Storage", $"Disk {name} · Write Speed", writeMb, "MB/s", "F2"));
                    }
                }
            }
            catch { }

            // 5. Network Throughput (Live RX/TX delta)
            try
            {
                long totalRx = 0, totalTx = 0;
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                    var stats = nic.GetIPStatistics();
                    totalRx += stats.BytesReceived;
                    totalTx += stats.BytesSent;
                }
                var now = DateTimeOffset.UtcNow;
                if (_lastNetSampleAt != default)
                {
                    var sec = Math.Max(0.2, (now - _lastNetSampleAt).TotalSeconds);
                    var rxKb = Math.Max(0, (totalRx - _lastNetRxBytes) / 1024.0 / sec);
                    var txKb = Math.Max(0, (totalTx - _lastNetTxBytes) / 1024.0 / sec);
                    readings.Add(new("net.rx", "Network", "Download Speed (RX)", rxKb, "KB/s", "F1"));
                    readings.Add(new("net.tx", "Network", "Upload Speed (TX)", txKb, "KB/s", "F1"));
                }
                _lastNetRxBytes = totalRx;
                _lastNetTxBytes = totalTx;
                _lastNetSampleAt = now;
            }
            catch { }

            // 6. OS System Counters (Processes & Threads)
            try
            {
                var procs = System.Diagnostics.Process.GetProcesses();
                var procCount = procs.Length;
                var threadCount = 0;
                foreach (var p in procs)
                {
                    try { threadCount += p.Threads.Count; } catch { }
                    finally { p.Dispose(); }
                }
                readings.Add(new("sys.processes", "System", "Active Processes", procCount, "", "F0"));
                readings.Add(new("sys.threads", "System", "Active Threads", threadCount, "", "F0"));
            }
            catch { }

            return new LiveSensorSnapshot(
                DateTimeOffset.Now,
                cpuLoad,
                usedGb,
                totalGb,
                ramPct,
                acpiTemp,
                diskTemps,
                readings);
        }, ct);
    }

    public string BuildJsonReport(FullSystemHardwareReport report) =>
        JsonSerializer.Serialize(report, PrettyJson);

    public string BuildTextReport(FullSystemHardwareReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("============================================================");
        sb.AppendLine("  ApriTweaker — Full System & Hardware Diagnostics Report");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Generated: {report.CollectedAt:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine("============================================================");
        sb.AppendLine();

        sb.AppendLine("[OS & PLATFORM]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  OS           : {report.Os.OsName} ({report.Os.Version}, Build {report.Os.BuildFull})");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Architecture : {report.Os.Architecture} | Host: {report.Os.ComputerName} | User: {report.Os.UserName}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Boot / Sec   : {report.Os.BootMode} | Secure Boot: {report.Os.SecureBootStatus} | TPM: {report.Os.TpmStatus}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Install Date : {report.Os.InstallDate} | Uptime: {report.Os.Uptime} | Chassis: {report.Os.SystemEnclosure}");
        sb.AppendLine();

        sb.AppendLine("[CPU]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Model        : {report.Cpu.Name}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Cores/Clock  : {report.Cpu.CoresDisplay} | {report.Cpu.ClockDisplay} | Socket: {report.Cpu.Socket}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Cache / Virt : {report.Cpu.CacheDisplay} | Virtualization: {(report.Cpu.VirtualizationEnabled ? "Enabled" : "Disabled")} | ACPI Temp: {report.Cpu.TempDisplay}");
        sb.AppendLine();

        sb.AppendLine("[MEMORY / RAM]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Summary      : {report.Ram.SummaryDisplay} | Slots: {report.Ram.SlotsDisplay}");
        foreach (var m in report.Ram.Modules)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - {m.Slot}: {m.CapacityDisplay} {m.MemoryType} @ {m.SpeedDisplay} | {m.Manufacturer} | {m.PartNumber} | {m.VoltageDisplay}");
        }
        sb.AppendLine();

        sb.AppendLine("[GPU & MONITORS]");
        foreach (var g in report.Gpus)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - GPU: {g.Name} | VRAM: {g.VramDisplay} | Driver: {g.DriverVersion} ({g.DriverDate}) | {g.ModeDisplay}");
        }
        foreach (var mon in report.Monitors)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - Monitor: {mon.Name} ({mon.Manufacturer}, {mon.ManufactureYear}) | SN: {mon.SerialNumber} | {mon.Resolution}");
        }
        sb.AppendLine();

        sb.AppendLine("[STORAGE & S.M.A.R.T.]");
        foreach (var d in report.PhysicalDisks)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - Disk #{d.Index}: {d.Model} ({d.SizeDisplay}, {d.InterfaceDisplay}) | Health: {d.HealthStatus} | Temp: {d.TempDisplay} | Life: {d.WearDisplay} | Hours: {d.HoursDisplay} | Errors: {d.ErrorsDisplay}");
        }
        foreach (var v in report.Volumes)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - Volume {v.DriveLetter} ({v.Label}, {v.FileSystem}): {v.SpaceDisplay}");
        }
        sb.AppendLine();

        sb.AppendLine("[MOTHERBOARD & BIOS]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  Board        : {report.Motherboard.BoardManufacturer} {report.Motherboard.BoardProduct} (Rev {report.Motherboard.BoardVersion})");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  BIOS         : {report.Motherboard.BiosVendor} {report.Motherboard.BiosVersion} ({report.Motherboard.BiosReleaseDate}, SMBIOS {report.Motherboard.SmbiosVersion})");
        if (report.Battery.HasBattery)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  Battery      : {report.Battery.DeviceName} | Health: {report.Battery.HealthPercent:F1}% | {report.Battery.FullChargeCapacityMwh}/{report.Battery.DesignCapacityMwh} mWh | Cycles: {report.Battery.CycleCount}");
        }
        sb.AppendLine();

        sb.AppendLine("[NETWORK & AUDIO]");
        foreach (var n in report.NetworkAdapters)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - NIC: {n.Name} ({n.Status}, {n.LinkSpeed}) | IPv4: {n.Ipv4} | MAC: {n.MacAddress} | DNS: {n.DnsServers}");
        }
        foreach (var a in report.AudioDevices)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - Audio: {a.Name} ({a.Manufacturer}) [{a.Status}]");
        }
        if (report.ProblemDevices.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("[PROBLEM DEVICES]");
            foreach (var p in report.ProblemDevices)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"  ! {p.Name} (Error Code {p.ErrorCode})");
            }
        }

        return sb.ToString();
    }

    private static OsOverviewInfo CollectOsOverview()
    {
        var osName = "Windows";
        var displayVersion = string.Empty;
        var buildNumber = Environment.OSVersion.Version.Build.ToString(CultureInfo.InvariantCulture);
        var ubr = string.Empty;
        var installDate = "—";

        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var cv = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false);
            if (cv is not null)
            {
                osName = cv.GetValue("ProductName")?.ToString() ?? osName;
                displayVersion = cv.GetValue("DisplayVersion")?.ToString()
                                 ?? cv.GetValue("ReleaseId")?.ToString()
                                 ?? string.Empty;
                buildNumber = cv.GetValue("CurrentBuildNumber")?.ToString() ?? buildNumber;
                ubr = cv.GetValue("UBR")?.ToString() ?? string.Empty;
                if (int.TryParse(buildNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b) && b >= 22000)
                {
                    osName = osName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
                }
                if (cv.GetValue("InstallDate") is int unixSec && unixSec > 0)
                {
                    installDate = DateTimeOffset.FromUnixTimeSeconds(unixSec).ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }
        }
        catch { }

        var buildFull = string.IsNullOrEmpty(ubr) ? buildNumber : $"{buildNumber}.{ubr}";
        var uptimeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
        var uptime = uptimeSpan.Days > 0
            ? $"{uptimeSpan.Days}d {uptimeSpan.Hours}h {uptimeSpan.Minutes}m"
            : $"{uptimeSpan.Hours}h {uptimeSpan.Minutes}m";

        var (bootMode, secureBoot) = ReadBootAndSecureBoot();
        var tpm = ReadTpmStatus();
        var chassis = ReadChassisType();

        return new OsOverviewInfo(
            OsName: osName.Trim(),
            Version: string.IsNullOrWhiteSpace(displayVersion) ? "—" : displayVersion,
            BuildFull: buildFull,
            Architecture: RuntimeInformation.OSArchitecture.ToString(),
            ComputerName: Environment.MachineName,
            UserName: Environment.UserName,
            InstallDate: installDate,
            Uptime: uptime,
            BootMode: bootMode,
            SecureBootStatus: secureBoot,
            TpmStatus: tpm,
            SystemEnclosure: chassis);
    }

    private static CpuDetailInfo CollectCpuInfo()
    {
        var name = "Unknown CPU";
        var vendor = "—";
        var socket = "—";
        var cores = Environment.ProcessorCount;
        var logical = Environment.ProcessorCount;
        var maxClock = 0;
        var curClock = 0;
        var l2 = 0;
        var l3 = 0;
        var virt = false;
        var load = 0;

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Manufacturer, SocketDesignation, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, CurrentClockSpeed, L2CacheSize, L3CacheSize, VirtualizationFirmwareEnabled, LoadPercentage FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    name = (obj["Name"]?.ToString() ?? name).Trim();
                    vendor = (obj["Manufacturer"]?.ToString() ?? vendor).Trim();
                    var rawSocket = (obj["SocketDesignation"]?.ToString() ?? socket).Trim();
                    socket = ResolveSocketDisplay(rawSocket, name);
                    cores = Math.Max(1, ReadInt(obj, "NumberOfCores"));
                    logical = Math.Max(cores, ReadInt(obj, "NumberOfLogicalProcessors"));
                    maxClock = ReadInt(obj, "MaxClockSpeed");
                    curClock = ReadInt(obj, "CurrentClockSpeed");
                    l2 = ReadInt(obj, "L2CacheSize");
                    l3 = ReadInt(obj, "L3CacheSize");
                    virt = obj["VirtualizationFirmwareEnabled"] is true;
                    load = Math.Max(0, ReadInt(obj, "LoadPercentage"));
                    break;
                }
            }
        }
        catch { }

        // If Hyper-V / VBS / WSL2 is active, Win32_Processor.VirtualizationFirmwareEnabled reports False; check HypervisorPresent.
        if (!virt && IsHypervisorPresent())
        {
            virt = true;
        }

        // Read live Turbo Boost clock via Processor Performance counter (matches Task Manager).
        var liveClock = ReadLiveCpuClockMhz(maxClock);
        if (liveClock > 0) curClock = liveClock;

        return new CpuDetailInfo(
            name, vendor, socket, RuntimeInformation.ProcessArchitecture.ToString(),
            cores, logical, maxClock, curClock, l2, l3, virt, load, ReadAcpiTemperatureC());
    }

    private static RamSummaryInfo CollectRamInfo()
    {
        var (totalOs, availOs) = ReadOsMemoryBytes();
        var modules = new List<RamModuleInfo>();

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceLocator, BankLabel, Manufacturer, Capacity, SMBIOSMemoryType, MemoryType, ConfiguredClockSpeed, Speed, FormFactor, ConfiguredVoltage, PartNumber, SerialNumber FROM Win32_PhysicalMemory");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var slot = obj["DeviceLocator"]?.ToString()?.Trim();
                    if (string.IsNullOrWhiteSpace(slot)) slot = obj["BankLabel"]?.ToString()?.Trim() ?? "DIMM";
                    var mfg = (obj["Manufacturer"]?.ToString() ?? "Unknown").Trim();
                    var cap = ReadLong(obj, "Capacity");
                    var smbiosType = ReadInt(obj, "SMBIOSMemoryType");
                    var legacyType = ReadInt(obj, "MemoryType");
                    var memType = MapMemoryType(smbiosType > 0 ? smbiosType : legacyType);
                    var speed = ReadInt(obj, "ConfiguredClockSpeed");
                    if (speed <= 0) speed = ReadInt(obj, "Speed");
                    var form = MapFormFactor(ReadInt(obj, "FormFactor"));
                    var mv = ReadInt(obj, "ConfiguredVoltage");
                    var volt = mv > 0 ? $"{(mv / 1000d).ToString("F2", CultureInfo.InvariantCulture)} V" : "—";
                    var part = (obj["PartNumber"]?.ToString() ?? "—").Trim();
                    var sn = (obj["SerialNumber"]?.ToString() ?? "—").Trim();

                    modules.Add(new RamModuleInfo(slot, mfg, cap, memType, speed, form, volt, part, sn));
                }
            }
        }
        catch { }

        var totalSlots = modules.Count;
        long maxCap = 0;
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT MemoryDevices, MaxCapacity, MaxCapacityEx FROM Win32_PhysicalMemoryArray");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var slots = ReadInt(obj, "MemoryDevices");
                    if (slots > totalSlots) totalSlots = slots;
                    var maxKb = ReadLong(obj, "MaxCapacityEx");
                    if (maxKb <= 0) maxKb = ReadLong(obj, "MaxCapacity");
                    if (maxKb > 0) maxCap = maxKb * 1024L;
                }
            }
        }
        catch { }

        if (totalOs <= 0 && modules.Count > 0)
            totalOs = modules.Sum(m => m.CapacityBytes);

        return new RamSummaryInfo(totalOs, availOs, modules.Count, totalSlots, maxCap, modules);
    }

    private static IReadOnlyList<GpuDetailInfo> CollectGpus()
    {
        var regVramMap = ReadRegistryGpuVramMap();
        var list = new List<GpuDetailInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, AdapterCompatibility, AdapterRAM, DriverVersion, DriverDate, VideoProcessor, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var name = (obj["Name"]?.ToString() ?? "Unknown GPU").Trim();
                    var vendor = (obj["AdapterCompatibility"]?.ToString() ?? "—").Trim();
                    var wmiRam = ReadLong(obj, "AdapterRAM");
                    var vram = regVramMap.TryGetValue(name, out var exactVram) && exactVram > 0 ? exactVram : wmiRam;
                    var drvVer = (obj["DriverVersion"]?.ToString() ?? "—").Trim();
                    var drvDate = FormatWmiDate(obj["DriverDate"]?.ToString());
                    var proc = (obj["VideoProcessor"]?.ToString() ?? "—").Trim();
                    var w = ReadInt(obj, "CurrentHorizontalResolution");
                    var h = ReadInt(obj, "CurrentVerticalResolution");
                    var hz = ReadInt(obj, "CurrentRefreshRate");
                    var res = (w > 0 && h > 0) ? $"{w} × {h}" : "—";

                    list.Add(new GpuDetailInfo(name, vendor, vram, drvVer, drvDate, proc, res, hz));
                }
            }
        }
        catch { }
        return list;
    }

    private static IReadOnlyList<MonitorDetailInfo> CollectMonitors()
    {
        var list = new List<MonitorDetailInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT ManufacturerName, UserFriendlyName, SerialNumberID, YearOfManufacture FROM WmiMonitorID");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var mfg = MapEdidManufacturer(DecodeUShortString(obj["ManufacturerName"]));
                    var name = DecodeUShortString(obj["UserFriendlyName"]);
                    var sn = DecodeUShortString(obj["SerialNumberID"]);
                    var year = ReadInt(obj, "YearOfManufacture");
                    if (string.IsNullOrWhiteSpace(name)) name = "Generic PnP Monitor";
                    list.Add(new MonitorDetailInfo(name, string.IsNullOrWhiteSpace(mfg) ? "—" : mfg, string.IsNullOrWhiteSpace(sn) ? "—" : sn, year, "Active Display"));
                }
            }
        }
        catch { }
        return list;
    }

    private static IReadOnlyList<PhysicalDiskDetailInfo> CollectPhysicalDisks()
    {
        var list = new List<PhysicalDiskDetailInfo>();
        var ataSmartList = ReadAtaSmartDataList();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\Microsoft\Windows\Storage",
                "SELECT ObjectId, DeviceId, FriendlyName, MediaType, BusType, Size, FirmwareVersion, SerialNumber, HealthStatus FROM MSFT_PhysicalDisk");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var devIdStr = obj["DeviceId"]?.ToString() ?? "0";
                    _ = int.TryParse(devIdStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx);
                    var model = (obj["FriendlyName"]?.ToString() ?? $"Disk {idx}").Trim();
                    var media = MapStorageMediaType(ReadInt(obj, "MediaType"));
                    var bus = MapStorageBusType(ReadInt(obj, "BusType"));
                    var size = ReadLong(obj, "Size");
                    var fw = (obj["FirmwareVersion"]?.ToString() ?? "—").Trim();
                    var sn = (obj["SerialNumber"]?.ToString() ?? "—").Trim();
                    var health = MapHealthStatus(ReadInt(obj, "HealthStatus"));

                    var rel = ReadRelatedStorageReliability(obj);
                    int? tempC = rel.TempC;
                    int? wearPct = media.Equals("SSD", StringComparison.OrdinalIgnoreCase) && rel.WearPct is > 0 ? rel.WearPct : null;
                    long? hours = rel.PowerOnHours;
                    long? readErr = rel.ReadErrors;
                    long? writeErr = rel.WriteErrors;

                    if (bus.Equals("NVMe", StringComparison.OrdinalIgnoreCase))
                    {
                        var nvme = TryReadNvmeSmartLog(idx);
                        if (nvme.HasValue)
                        {
                            if (nvme.Value.TempC is > 0 and < 120) tempC = nvme.Value.TempC;
                            if (nvme.Value.PercentageUsed is >= 0 and <= 100) wearPct = nvme.Value.PercentageUsed;
                            if (nvme.Value.PowerOnHours > 0) hours = nvme.Value.PowerOnHours;
                            if (nvme.Value.MediaErrors >= 0) readErr = nvme.Value.MediaErrors;
                        }
                        else if (media.Equals("SSD", StringComparison.OrdinalIgnoreCase) && wearPct is null && rel.WearPct == 0)
                        {
                            wearPct = 0;
                        }
                    }
                    else
                    {
                        var ata = FindMatchingAtaSmart(ataSmartList, model);
                        if (ata.HasValue)
                        {
                            if (ata.Value.TempC is > 0 and < 120) tempC ??= ata.Value.TempC;
                            if (ata.Value.PowerOnHours > 0) hours ??= ata.Value.PowerOnHours;
                            if (media.Equals("SSD", StringComparison.OrdinalIgnoreCase) && ata.Value.WearPercent is >= 0 and <= 100)
                                wearPct = ata.Value.WearPercent;
                        }
                        if (!media.Equals("SSD", StringComparison.OrdinalIgnoreCase))
                            wearPct = null;
                    }

                    list.Add(new PhysicalDiskDetailInfo(
                        idx, model, media, bus, size, fw, sn, health,
                        tempC, wearPct, hours, readErr, writeErr));
                }
            }
        }
        catch { }

        if (list.Count == 0)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Index, Model, InterfaceType, Size, FirmwareRevision, SerialNumber, Status FROM Win32_DiskDrive");
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                    {
                        list.Add(new PhysicalDiskDetailInfo(
                            ReadInt(obj, "Index"),
                            (obj["Model"]?.ToString() ?? "Disk").Trim(),
                            "Drive",
                            (obj["InterfaceType"]?.ToString() ?? "—").Trim(),
                            ReadLong(obj, "Size"),
                            (obj["FirmwareRevision"]?.ToString() ?? "—").Trim(),
                            (obj["SerialNumber"]?.ToString() ?? "—").Trim(),
                            (obj["Status"]?.ToString() ?? "OK").Trim(),
                            null, null, null, null, null));
                    }
                }
            }
            catch { }
        }

        return list.OrderBy(d => d.Index).ToList();
    }

    private static IReadOnlyList<LogicalVolumeInfo> CollectLogicalVolumes()
    {
        var list = new List<LogicalVolumeInfo>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (!d.IsReady) continue;
                list.Add(new LogicalVolumeInfo(
                    d.Name.TrimEnd('\\'),
                    string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel,
                    d.DriveFormat,
                    d.TotalSize,
                    d.AvailableFreeSpace));
            }
        }
        catch { }
        return list;
    }

    private static MotherboardBiosInfo CollectMotherboardBios()
    {
        string bm = "—", bp = "—", bv = "—", bs = "—";
        string bVendor = "—", bVer = "—", bDate = "—", smbios = "—";

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Manufacturer, Product, Version, SerialNumber FROM Win32_BaseBoard");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    bm = (obj["Manufacturer"]?.ToString() ?? "—").Trim();
                    bp = (obj["Product"]?.ToString() ?? "—").Trim();
                    bv = (obj["Version"]?.ToString() ?? "—").Trim();
                    bs = (obj["SerialNumber"]?.ToString() ?? "—").Trim();
                    break;
                }
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate, SMBIOSMajorVersion, SMBIOSMinorVersion FROM Win32_BIOS");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    bVendor = (obj["Manufacturer"]?.ToString() ?? "—").Trim();
                    bVer = (obj["SMBIOSBIOSVersion"]?.ToString() ?? "—").Trim();
                    bDate = FormatWmiDate(obj["ReleaseDate"]?.ToString());
                    var maj = ReadInt(obj, "SMBIOSMajorVersion");
                    var min = ReadInt(obj, "SMBIOSMinorVersion");
                    smbios = maj > 0 ? $"{maj}.{min}" : "—";
                    break;
                }
            }
        }
        catch { }

        return new MotherboardBiosInfo(bm, bp, bv, bs, bVendor, bVer, bDate, smbios);
    }

    private static IReadOnlyList<NetworkAdapterDetailInfo> CollectNetworkAdapters()
    {
        var list = new List<NetworkAdapterDetailInfo>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var props = nic.GetIPProperties();
                var ipv4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "—";
                var ipv6 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && !a.Address.IsIPv6LinkLocal)?.Address.ToString() ?? "—";
                var gw = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "—";
                var dns = string.Join(", ", props.DnsAddresses.Where(d => d.AddressFamily == AddressFamily.InterNetwork).Select(d => d.ToString()));
                if (string.IsNullOrWhiteSpace(dns)) dns = "DHCP";
                var macBytes = nic.GetPhysicalAddress().GetAddressBytes();
                var mac = macBytes.Length > 0 ? string.Join("-", macBytes.Select(b => b.ToString("X2", CultureInfo.InvariantCulture))) : "—";
                var speed = nic.Speed >= 1_000_000_000L
                    ? $"{(nic.Speed / 1_000_000_000d).ToString("F1", CultureInfo.InvariantCulture)} Gbps"
                    : nic.Speed > 0
                        ? $"{(nic.Speed / 1_000_000d).ToString("F0", CultureInfo.InvariantCulture)} Mbps"
                        : "—";

                list.Add(new NetworkAdapterDetailInfo(nic.Name, nic.Description, nic.OperationalStatus.ToString(), speed, mac, ipv4, ipv6, gw, dns));
            }
        }
        catch { }
        return list.OrderByDescending(n => n.Status == "Up").ThenBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IReadOnlyList<PeripheralDeviceInfo> CollectAudioDevices()
    {
        var list = new List<PeripheralDeviceInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, Manufacturer, Status, ConfigManagerErrorCode FROM Win32_SoundDevice");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    list.Add(new PeripheralDeviceInfo(
                        (obj["Name"]?.ToString() ?? "Audio Device").Trim(),
                        "Audio",
                        (obj["Manufacturer"]?.ToString() ?? "—").Trim(),
                        (obj["Status"]?.ToString() ?? "OK").Trim(),
                        ReadInt(obj, "ConfigManagerErrorCode")));
                }
            }
        }
        catch { }
        return list;
    }

    private static IReadOnlyList<PeripheralDeviceInfo> CollectProblemDevices()
    {
        var list = new List<PeripheralDeviceInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, PNPClass, Manufacturer, Status, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    list.Add(new PeripheralDeviceInfo(
                        (obj["Name"]?.ToString() ?? "Unknown Device").Trim(),
                        (obj["PNPClass"]?.ToString() ?? "Device").Trim(),
                        (obj["Manufacturer"]?.ToString() ?? "—").Trim(),
                        (obj["Status"]?.ToString() ?? "Error").Trim(),
                        ReadInt(obj, "ConfigManagerErrorCode")));
                }
            }
        }
        catch { }
        return list;
    }

    private static (int? TempC, int? WearPct, long? PowerOnHours, long? ReadErrors, long? WriteErrors) ReadRelatedStorageReliability(ManagementObject physicalDisk)
    {
        try
        {
            foreach (ManagementObject rel in physicalDisk.GetRelated("MSFT_StorageReliabilityCounter"))
            {
                using (rel)
                {
                    int? temp = rel["Temperature"] is not null ? ReadInt(rel, "Temperature") : null;
                    if (temp is <= 0 or > 120) temp = null;
                    int? wear = rel["Wear"] is not null ? ReadInt(rel, "Wear") : null;
                    if (wear is < 0 or > 100) wear = null;
                    long? hours = rel["PowerOnHours"] is not null ? ReadLong(rel, "PowerOnHours") : null;
                    if (hours is <= 0) hours = null;
                    long? rErr = rel["ReadErrorsTotal"] is not null ? ReadLong(rel, "ReadErrorsTotal") : null;
                    long? wErr = rel["WriteErrorsTotal"] is not null ? ReadLong(rel, "WriteErrorsTotal") : null;
                    return (temp, wear, hours, rErr, wErr);
                }
            }
        }
        catch { }
        return (null, null, null, null, null);
    }

    private static IReadOnlyList<(string DiskName, int? TempC)> ReadDiskTemperatures()
    {
        var result = new List<(string, int?)>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\Microsoft\Windows\Storage",
                "SELECT ObjectId, DeviceId, FriendlyName, BusType FROM MSFT_PhysicalDisk");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var id = obj["DeviceId"]?.ToString() ?? string.Empty;
                    _ = int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx);
                    var name = (obj["FriendlyName"]?.ToString() ?? $"Disk {id}").Trim();
                    var bus = MapStorageBusType(ReadInt(obj, "BusType"));
                    int? tempC = null;
                    if (bus.Equals("NVMe", StringComparison.OrdinalIgnoreCase))
                    {
                        var nvme = TryReadNvmeSmartLog(idx);
                        if (nvme.HasValue && nvme.Value.TempC is > 0 and < 120) tempC = nvme.Value.TempC;
                    }
                    if (!tempC.HasValue)
                    {
                        var r = ReadRelatedStorageReliability(obj);
                        tempC = r.TempC;
                    }
                    result.Add((name, tempC));
                }
            }
        }
        catch { }
        return result;
    }

    private static Dictionary<string, long> ReadRegistryGpuVramMap()
    {
        var map = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var classKey = hklm.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}", false);
            if (classKey is null) return map;
            foreach (var sub in classKey.GetSubKeyNames())
            {
                if (sub.Length != 4 || !sub.All(char.IsDigit)) continue;
                using var adapter = classKey.OpenSubKey(sub, false);
                if (adapter is null) continue;
                var desc = adapter.GetValue("DriverDesc")?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(desc)) continue;
                var qw = adapter.GetValue("HardwareInformation.qwMemorySize") ?? adapter.GetValue("HardwareInformation.MemorySize");
                if (qw is long l && l > 0) map[desc] = l;
                else if (qw is int i && i != 0) map[desc] = (uint)i;
                else if (qw is byte[] b && b.Length >= 8)
                {
                    var val = BitConverter.ToInt64(b, 0);
                    if (val > 0) map[desc] = val;
                }
                else if (qw is byte[] b4 && b4.Length >= 4)
                {
                    var val = BitConverter.ToUInt32(b4, 0);
                    if (val > 0) map[desc] = val;
                }
            }
        }
        catch { }
        return map;
    }

    private static (long TotalBytes, long AvailableBytes) ReadOsMemoryBytes()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    return (ReadLong(obj, "TotalVisibleMemorySize") * 1024L, ReadLong(obj, "FreePhysicalMemory") * 1024L);
                }
            }
        }
        catch { }
        return (0, 0);
    }

    private static double? ReadAcpiTemperatureC()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var tenthsKelvin = ReadLong(obj, "CurrentTemperature");
                    if (tenthsKelvin > 2732)
                    {
                        var c = Math.Round((tenthsKelvin - 2732) / 10.0, 1);
                        if (c is > 5 and < 120) return c;
                    }
                }
            }
        }
        catch { }
        return null;
    }

    private static (string BootMode, string SecureBoot) ReadBootAndSecureBoot()
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var sbKey = hklm.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", false);
            if (sbKey is not null)
            {
                var enabled = sbKey.GetValue("UEFISecureBootEnabled") is int i && i == 1;
                return ("UEFI", enabled ? "Enabled" : "Disabled");
            }
        }
        catch { }
        return ("Legacy / Unknown", "Unavailable");
    }

    private static string ReadTpmStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\CIMV2\Security\MicrosoftTpm", "SELECT SpecVersion, IsEnabled_InitialValue FROM Win32_Tpm");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var spec = (obj["SpecVersion"]?.ToString() ?? "2.0").Split(',')[0].Trim();
                    var enabled = obj["IsEnabled_InitialValue"] is true;
                    return enabled ? $"TPM {spec} (Ready)" : $"TPM {spec} (Disabled)";
                }
            }
        }
        catch { }
        return "—";
    }

    private static string ReadChassisType()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT ChassisTypes FROM Win32_SystemEnclosure");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    if (obj["ChassisTypes"] is ushort[] types && types.Length > 0)
                    {
                        return types[0] switch
                        {
                            8 or 9 or 10 or 11 or 14 or 31 or 32 => "Laptop / Notebook",
                            30 => "Tablet",
                            13 => "All-in-One",
                            35 or 36 => "Mini PC",
                            _ => "Desktop PC"
                        };
                    }
                }
            }
        }
        catch { }
        return "Desktop PC";
    }

    public static string ResolveSocketDisplay(string rawSocket, string cpuName)
    {
        var s = (rawSocket ?? string.Empty).Trim();
        var cpu = (cpuName ?? string.Empty).ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(s) || s.Equals("U3E1", StringComparison.OrdinalIgnoreCase) || s.Equals("CPU 1", StringComparison.OrdinalIgnoreCase))
        {
            if (cpu.Contains("12") || cpu.Contains("13") || cpu.Contains("14"))
            {
                if (cpu.Contains("I3-12") || cpu.Contains("I5-12") || cpu.Contains("I7-12") || cpu.Contains("I9-12")
                    || cpu.Contains("I3-13") || cpu.Contains("I5-13") || cpu.Contains("I7-13") || cpu.Contains("I9-13")
                    || cpu.Contains("I3-14") || cpu.Contains("I5-14") || cpu.Contains("I7-14") || cpu.Contains("I9-14"))
                {
                    return string.IsNullOrWhiteSpace(s) ? "LGA 1700" : $"LGA 1700 ({s})";
                }
            }
            if (cpu.Contains("I3-10") || cpu.Contains("I5-10") || cpu.Contains("I7-10") || cpu.Contains("I9-10")
                || cpu.Contains("I3-11") || cpu.Contains("I5-11") || cpu.Contains("I7-11") || cpu.Contains("I9-11"))
            {
                return string.IsNullOrWhiteSpace(s) ? "LGA 1200" : $"LGA 1200 ({s})";
            }
            if (cpu.Contains("CORE(TM) ULTRA") || cpu.Contains("CORE ULTRA"))
            {
                return string.IsNullOrWhiteSpace(s) ? "LGA 1851" : $"LGA 1851 ({s})";
            }
            if (cpu.Contains("RYZEN") && (cpu.Contains(" 7") || cpu.Contains(" 8") || cpu.Contains(" 9")))
            {
                return "AM5";
            }
            if (cpu.Contains("RYZEN"))
            {
                return "AM4";
            }
        }

        return string.IsNullOrWhiteSpace(s) ? "—" : s;
    }

    private static bool IsHypervisorPresent()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT HypervisorPresent FROM Win32_ComputerSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    return obj["HypervisorPresent"] is true;
                }
            }
        }
        catch { }
        return false;
    }

    private static int ReadLiveCpuClockMhz(int baseClockMhz)
    {
        if (baseClockMhz <= 0) return 0;
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT PercentProcessorPerformance FROM Win32_PerfFormattedData_Counters_ProcessorInformation WHERE Name='_Total'");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var pct = ReadInt(obj, "PercentProcessorPerformance");
                    if (pct > 0)
                        return (int)Math.Round(baseClockMhz * (pct / 100.0));
                }
            }
        }
        catch { }
        return 0;
    }

    private readonly record struct AtaSmartSummary(string InstanceName, int? TempC, int? WearPercent, long? PowerOnHours);
    private readonly record struct NvmeSmartSummary(int? TempC, int? PercentageUsed, long PowerOnHours, long MediaErrors);

    private static List<AtaSmartSummary> ReadAtaSmartDataList()
    {
        var list = new List<AtaSmartSummary>();
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT InstanceName, VendorSpecific FROM MSStorageDriver_ATAPISmartData");
            foreach (ManagementObject obj in searcher.Get())
            {
                using (obj)
                {
                    var inst = obj["InstanceName"]?.ToString() ?? string.Empty;
                    if (obj["VendorSpecific"] is not byte[] v || v.Length < 14) continue;

                    int? temp = null;
                    int? wear = null;
                    long? hours = null;

                    for (int i = 2; i <= v.Length - 12; i += 12)
                    {
                        byte id = v[i];
                        if (id == 0) continue;
                        byte cur = v[i + 3];
                        uint raw = BitConverter.ToUInt32(v, i + 5);

                        switch (id)
                        {
                            case 9: // Power-On Hours
                                if (raw > 0 && raw < 2_000_000) hours = raw;
                                break;
                            case 194: // Temperature (low byte is Celsius)
                                int t = (int)(raw & 0xFF);
                                if (t is > 5 and < 110) temp = t;
                                break;
                            case 169: // Remaining Lifetime % (Transcend, Kingston, Realtek)
                                if (raw is > 0 and <= 100) wear = 100 - (int)raw;
                                else if (cur is > 0 and <= 100) wear = 100 - cur;
                                break;
                            case 231: // SSD Life Left (Kingston, Intel, SandForce)
                            case 233: // Media Wearout Indicator
                            case 177: // Wear Leveling Count (Samsung)
                                if (wear is null && cur is > 0 and <= 100) wear = 100 - cur;
                                break;
                            case 202: // Percentage Lifetime Used (Crucial/Micron)
                                if (wear is null && raw <= 100) wear = (int)raw;
                                break;
                        }
                    }

                    list.Add(new AtaSmartSummary(inst, temp, wear, hours));
                }
            }
        }
        catch { }
        return list;
    }

    private static AtaSmartSummary? FindMatchingAtaSmart(List<AtaSmartSummary> list, string model)
    {
        if (list.Count == 0 || string.IsNullOrWhiteSpace(model)) return null;
        var tokens = model.Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 4)
            .ToArray();
        foreach (var item in list)
        {
            if (tokens.Any(t => item.InstanceName.Contains(t, StringComparison.OrdinalIgnoreCase)))
                return item;
        }
        return null;
    }

    private static NvmeSmartSummary? TryReadNvmeSmartLog(int physicalDriveIndex)
    {
        const uint GENERIC_READ = 0x80000000;
        const uint FILE_SHARE_READ = 1;
        const uint FILE_SHARE_WRITE = 2;
        const uint OPEN_EXISTING = 3;
        const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x002D1400;

        using var handle = CreateFileW($@"\\.\PhysicalDrive{physicalDriveIndex}", GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        try
        {
            // STORAGE_PROPERTY_QUERY (12 bytes) + STORAGE_PROTOCOL_SPECIFIC_DATA (40 bytes) + 512-byte NVMe SMART log
            const int queryHeaderSize = 8;  // PropertyId (4) + QueryType (4)
            const int protoDataSize = 40;   // STORAGE_PROTOCOL_SPECIFIC_DATA
            const int logSize = 512;
            var buffer = new byte[queryHeaderSize + protoDataSize + logSize];

            BitConverter.GetBytes(49).CopyTo(buffer, 0);              // StorageAdapterProtocolSpecificProperty = 49 (or Device = 50)
            BitConverter.GetBytes(0).CopyTo(buffer, 4);               // PropertyStandardQuery = 0
            BitConverter.GetBytes(3).CopyTo(buffer, 8);               // ProtocolTypeNvme = 3
            BitConverter.GetBytes(2).CopyTo(buffer, 12);              // NVMeDataTypeLogPage = 2
            BitConverter.GetBytes(2).CopyTo(buffer, 16);              // NVME_LOG_PAGE_HEALTH_INFO = 0x02
            BitConverter.GetBytes(0).CopyTo(buffer, 20);              // ProtocolDataRequestSubValue = 0
            BitConverter.GetBytes(protoDataSize).CopyTo(buffer, 24);  // ProtocolDataOffset
            BitConverter.GetBytes(logSize).CopyTo(buffer, 28);        // ProtocolDataLength

            if (!DeviceIoControl(handle, IOCTL_STORAGE_QUERY_PROPERTY, buffer, buffer.Length, buffer, buffer.Length, out _, IntPtr.Zero))
            {
                // Fallback to StorageDeviceProtocolSpecificProperty = 50
                BitConverter.GetBytes(50).CopyTo(buffer, 0);
                if (!DeviceIoControl(handle, IOCTL_STORAGE_QUERY_PROPERTY, buffer, buffer.Length, buffer, buffer.Length, out _, IntPtr.Zero))
                    return null;
            }

            // Output: STORAGE_PROTOCOL_DATA_DESCRIPTOR (Version=4, Size=4, ProtocolSpecificData=40) -> log starts at offset 48
            const int logOffset = 8 + protoDataSize;
            int tempKelvin = BitConverter.ToUInt16(buffer, logOffset + 1);
            int? tempC = tempKelvin > 273 ? tempKelvin - 273 : null;
            int pctUsed = buffer[logOffset + 5];
            long powerOnHours = (long)BitConverter.ToUInt64(buffer, logOffset + 128);
            long mediaErrors = (long)BitConverter.ToUInt64(buffer, logOffset + 160);

            return new NvmeSmartSummary(tempC, pctUsed <= 100 ? pctUsed : 100, powerOnHours, mediaErrors);
        }
        catch
        {
            return null;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes,
        uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        Microsoft.Win32.SafeHandles.SafeFileHandle hDevice, uint dwIoControlCode,
        byte[] lpInBuffer, int nInBufferSize, byte[] lpOutBuffer, int nOutBufferSize,
        out uint lpBytesReturned, IntPtr lpOverlapped);

    public static string MapMemoryType(int code) => code switch
    {
        20 => "DDR",
        21 => "DDR2",
        24 => "DDR3",
        26 => "DDR4",
        27 => "LPDDR",
        28 => "LPDDR2",
        29 => "LPDDR3",
        30 => "LPDDR4",
        34 => "DDR5",
        35 => "LPDDR5",
        _ => "RAM"
    };

    private static string MapFormFactor(int code) => code switch
    {
        8 => "DIMM",
        12 => "SODIMM",
        _ => "Module"
    };

    public static string MapStorageMediaType(int code) => code switch
    {
        3 => "HDD",
        4 => "SSD",
        5 => "SCM",
        _ => "Drive"
    };

    public static string MapStorageBusType(int code) => code switch
    {
        7 => "USB",
        8 => "RAID",
        11 => "SATA",
        17 => "NVMe",
        _ => "Other"
    };

    public static string MapEdidManufacturer(string code) => code.ToUpperInvariant() switch
    {
        "AUS" or "ACI" => "ASUS",
        "SAM" => "Samsung",
        "GSM" or "LGD" => "LG",
        "DEL" => "Dell",
        "BNQ" => "BenQ",
        "MSI" => "MSI",
        "ACR" => "Acer",
        "AOC" => "AOC",
        "HWP" or "HPN" => "HP",
        "LEN" => "Lenovo",
        "PHL" => "Philips",
        "VSC" => "ViewSonic",
        "GBT" => "Gigabyte",
        "ENC" => "EIZO",
        "IVM" => "iiyama",
        "NEC" => "NEC",
        "SNY" => "Sony",
        "APP" => "Apple",
        _ => code
    };

    public static string MapHealthStatus(int code) => code switch
    {
        0 => "Healthy",
        1 => "Warning",
        2 => "Unhealthy",
        _ => "Unknown"
    };

    private static string FormatWmiDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length < 8) return "—";
        return $"{raw[..4]}-{raw[4..6]}-{raw[6..8]}";
    }

    private static string DecodeUShortString(object? val)
    {
        if (val is not ushort[] arr) return string.Empty;
        var chars = arr.TakeWhile(c => c != 0).Select(c => (char)c).ToArray();
        return new string(chars).Trim();
    }

    private static int ReadInt(ManagementBaseObject obj, string prop)
    {
        try
        {
            var v = obj[prop];
            return v is null ? 0 : Convert.ToInt32(v, CultureInfo.InvariantCulture);
        }
        catch { return 0; }
    }

    private static long ReadLong(ManagementBaseObject obj, string prop)
    {
        try
        {
            var v = obj[prop];
            return v is null ? 0L : Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }
        catch { return 0L; }
    }
}
