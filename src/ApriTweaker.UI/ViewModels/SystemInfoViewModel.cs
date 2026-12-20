using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public enum SystemInfoTab
{
    Overview,
    Cpu,
    Ram,
    Gpu,
    Storage,
    Motherboard,
    Devices,
    Sensors
}

public sealed record DiskTempDisplayItem(string DiskName, string TempDisplay);

public sealed class SensorDailyStatRecord
{
    public double Min { get; set; }
    public double Max { get; set; }
    public double Sum { get; set; }
    public long Count { get; set; }
}

public sealed class SensorDailyStoreFile
{
    public string DateKey { get; set; } = string.Empty;
    public Dictionary<string, SensorDailyStatRecord> Stats { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed partial class SensorRowViewModel : ObservableObject
{
    public string Id { get; }
    public string Group { get; }
    public string Name { get; }
    public string Unit { get; }
    public string Format { get; }

    [ObservableProperty]
    private string _currentDisplay = "—";

    [ObservableProperty]
    private string _minDisplay = "—";

    [ObservableProperty]
    private string _avgDisplay = "—";

    [ObservableProperty]
    private string _maxDisplay = "—";

    public SensorRowViewModel(string id, string group, string name, string unit, string format)
    {
        Id = id;
        Group = group;
        Name = name;
        Unit = unit;
        Format = format;
    }

    public void UpdateValues(double current, double min, double avg, double max)
    {
        var suffix = string.IsNullOrEmpty(Unit) ? string.Empty : $" {Unit}";
        CurrentDisplay = $"{current.ToString(Format, CultureInfo.InvariantCulture)}{suffix}";
        MinDisplay = $"{min.ToString(Format, CultureInfo.InvariantCulture)}{suffix}";
        AvgDisplay = $"{avg.ToString(Format, CultureInfo.InvariantCulture)}{suffix}";
        MaxDisplay = $"{max.ToString(Format, CultureInfo.InvariantCulture)}{suffix}";
    }
}

public sealed class SensorGroupViewModel
{
    public string GroupKey { get; }
    public string DisplayName => GroupKey switch
    {
        "CPU" => AppLocalization.Pick("Процессор (CPU)", "Processor (CPU)"),
        "Memory" => AppLocalization.Pick("Оперативная память (RAM)", "Memory (RAM)"),
        "GPU" => AppLocalization.Pick("Видеокарта (GPU)", "Graphics (GPU)"),
        "Storage" => AppLocalization.Pick("Накопители (S.M.A.R.T. и активность)", "Storage (S.M.A.R.T. & Activity)"),
        "Network" => AppLocalization.Pick("Сеть (Трафик)", "Network (Throughput)"),
        "System" => AppLocalization.Pick("Система (ОС)", "System (OS)"),
        _ => GroupKey
    };

    public ObservableCollection<SensorRowViewModel> Sensors { get; } = [];

    public SensorGroupViewModel(string groupKey)
    {
        GroupKey = groupKey;
    }
}

public sealed partial class SystemInfoViewModel : ObservableObject
{
    private readonly ISystemInfoService _service;
    private readonly IFileDialogService _fileDialogs;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private readonly Dictionary<string, SensorRowViewModel> _sensorRows = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SensorGroupViewModel> _groupMap = new(StringComparer.OrdinalIgnoreCase);
    private SensorDailyStoreFile _dailyStore = new();
    private CancellationTokenSource? _liveCts;
    private int _ticksSinceSave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverviewTab))]
    [NotifyPropertyChangedFor(nameof(IsCpuTab))]
    [NotifyPropertyChangedFor(nameof(IsRamTab))]
    [NotifyPropertyChangedFor(nameof(IsGpuTab))]
    [NotifyPropertyChangedFor(nameof(IsStorageTab))]
    [NotifyPropertyChangedFor(nameof(IsMotherboardTab))]
    [NotifyPropertyChangedFor(nameof(IsDevicesTab))]
    [NotifyPropertyChangedFor(nameof(IsSensorsTab))]
    private SystemInfoTab _activeTab = SystemInfoTab.Overview;

    public bool IsOverviewTab => ActiveTab == SystemInfoTab.Overview;
    public bool IsCpuTab => ActiveTab == SystemInfoTab.Cpu;
    public bool IsRamTab => ActiveTab == SystemInfoTab.Ram;
    public bool IsGpuTab => ActiveTab == SystemInfoTab.Gpu;
    public bool IsStorageTab => ActiveTab == SystemInfoTab.Storage;
    public bool IsMotherboardTab => ActiveTab == SystemInfoTab.Motherboard;
    public bool IsDevicesTab => ActiveTab == SystemInfoTab.Devices;
    public bool IsSensorsTab => ActiveTab == SystemInfoTab.Sensors;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReport))]
    private FullSystemHardwareReport? _report;

    public bool HasReport => Report is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LiveToggleLabel))]
    private bool _isLiveMonitoring;

    public string LiveToggleLabel => IsLiveMonitoring
        ? L("Пауза Live ●", "Pause Live ●")
        : L("Возобновить Live", "Resume Live");

    [ObservableProperty]
    private LiveSensorSnapshot? _liveSensors;

    [ObservableProperty]
    private string _sensorsLastUpdated = "--:--:--";

    [ObservableProperty]
    private string _batterySummaryText = string.Empty;

    [ObservableProperty]
    private bool _hasProblemDevices;

    public BulkObservableCollection<RamModuleInfo> RamModules { get; } = [];
    public BulkObservableCollection<GpuDetailInfo> Gpus { get; } = [];
    public BulkObservableCollection<MonitorDetailInfo> Monitors { get; } = [];
    public BulkObservableCollection<PhysicalDiskDetailInfo> PhysicalDisks { get; } = [];
    public BulkObservableCollection<LogicalVolumeInfo> Volumes { get; } = [];
    public BulkObservableCollection<NetworkAdapterDetailInfo> NetworkAdapters { get; } = [];
    public BulkObservableCollection<PeripheralDeviceInfo> AudioDevices { get; } = [];
    public BulkObservableCollection<PeripheralDeviceInfo> ProblemDevices { get; } = [];
    public ObservableCollection<SensorGroupViewModel> SensorGroups { get; } = [];

    public SystemInfoViewModel(
        ISystemInfoService service,
        IFileDialogService fileDialogs,
        Action<string, string?, Action?> showSnackbar)
    {
        _service = service;
        _fileDialogs = fileDialogs;
        _showSnackbar = showSnackbar;
        LoadTodaySensorStats();
    }

    private static string L(string ru, string en) => AppLocalization.Pick(ru, en);

    [RelayCommand]
    private void SelectTab(string? key)
    {
        ActiveTab = key switch
        {
            "Cpu" => SystemInfoTab.Cpu,
            "Ram" => SystemInfoTab.Ram,
            "Gpu" => SystemInfoTab.Gpu,
            "Storage" => SystemInfoTab.Storage,
            "Motherboard" => SystemInfoTab.Motherboard,
            "Devices" => SystemInfoTab.Devices,
            "Sensors" => SystemInfoTab.Sensors,
            _ => SystemInfoTab.Overview
        };

        if (ActiveTab == SystemInfoTab.Sensors)
        {
            if (!IsLiveMonitoring) StartLiveMonitoring();
        }
        else
        {
            StopLiveMonitoring();
        }
    }

    [RelayCommand]
    public async Task RefreshAllAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var rep = await _service.CollectFullReportAsync();
            Report = rep;
            RamModules.ReplaceAll(rep.Ram.Modules);
            Gpus.ReplaceAll(rep.Gpus);
            Monitors.ReplaceAll(rep.Monitors);
            PhysicalDisks.ReplaceAll(rep.PhysicalDisks);
            Volumes.ReplaceAll(rep.Volumes);
            NetworkAdapters.ReplaceAll(rep.NetworkAdapters);
            AudioDevices.ReplaceAll(rep.AudioDevices);
            ProblemDevices.ReplaceAll(rep.ProblemDevices);
            HasProblemDevices = rep.ProblemDevices.Count > 0;
            UpdateBatteryText();
        }
        catch (Exception ex)
        {
            _showSnackbar($"{L("О системе", "System Info")}: {ex.Message}", null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ToggleLiveMonitoring()
    {
        if (IsLiveMonitoring) StopLiveMonitoring();
        else StartLiveMonitoring();
    }

    [RelayCommand]
    private void ResetDailySensorStats()
    {
        _dailyStore = new SensorDailyStoreFile { DateKey = TodayKey() };
        SaveTodaySensorStats();
        foreach (var row in _sensorRows.Values)
        {
            row.MinDisplay = "—";
            row.AvgDisplay = "—";
            row.MaxDisplay = "—";
        }
        _showSnackbar(L("Дневная статистика Min / Avg / Max датчиков сброшена.", "Today's Min / Avg / Max sensor stats reset."), null, null);
    }

    private void StartLiveMonitoring()
    {
        IsLiveMonitoring = true;
        var cts = new CancellationTokenSource();
        var prev = Interlocked.Exchange(ref _liveCts, cts);
        try { prev?.Cancel(); prev?.Dispose(); } catch { }
        _ = RunLiveLoopAsync(cts);
    }

    public void StopLiveMonitoring()
    {
        IsLiveMonitoring = false;
        var cts = Interlocked.Exchange(ref _liveCts, null);
        if (cts is not null)
        {
            try { cts.Cancel(); } catch { }
            try { cts.Dispose(); } catch { }
        }
        SaveTodaySensorStats();
    }

    private async Task RunLiveLoopAsync(CancellationTokenSource cts)
    {
        var ct = cts.Token;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var snap = await _service.ReadLiveSensorsAsync(ct);
                LiveSensors = snap;
                SensorsLastUpdated = snap.TimeDisplay;
                ApplySensorReadings(snap.Readings);

                _ticksSinceSave++;
                if (_ticksSinceSave >= 15)
                {
                    _ticksSinceSave = 0;
                    SaveTodaySensorStats();
                }

                await Task.Delay(1000, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal stop
        }
        catch (Exception ex)
        {
            IsLiveMonitoring = false;
            _showSnackbar($"Live Sensors: {ex.Message}", null, null);
        }
    }

    private void ApplySensorReadings(IReadOnlyList<HardwareSensorReading>? readings)
    {
        if (readings is null || readings.Count == 0) return;

        var today = TodayKey();
        if (!string.Equals(_dailyStore.DateKey, today, StringComparison.Ordinal))
        {
            _dailyStore = new SensorDailyStoreFile { DateKey = today };
        }

        foreach (var r in readings)
        {
            if (!_dailyStore.Stats.TryGetValue(r.Id, out var stat))
            {
                stat = new SensorDailyStatRecord { Min = r.Value, Max = r.Value, Sum = r.Value, Count = 1 };
                _dailyStore.Stats[r.Id] = stat;
            }
            else
            {
                if (r.Value < stat.Min) stat.Min = r.Value;
                if (r.Value > stat.Max) stat.Max = r.Value;
                stat.Sum += r.Value;
                stat.Count++;
            }

            if (!_sensorRows.TryGetValue(r.Id, out var row))
            {
                row = new SensorRowViewModel(r.Id, r.Group, r.Name, r.Unit, r.Format);
                _sensorRows[r.Id] = row;

                if (!_groupMap.TryGetValue(r.Group, out var grp))
                {
                    grp = new SensorGroupViewModel(r.Group);
                    _groupMap[r.Group] = grp;
                    SensorGroups.Add(grp);
                }
                grp.Sensors.Add(row);
            }

            var avg = stat.Count > 0 ? stat.Sum / stat.Count : r.Value;
            row.UpdateValues(r.Value, stat.Min, avg, stat.Max);
        }
    }

    [RelayCommand]
    private async Task ExportTextReportAsync()
    {
        if (Report is null) return;
        var path = _fileDialogs.PickSaveTextPath($"apritweaker-sysinfo-{DateTime.Now:yyyyMMdd-HHmm}.txt");
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            var txt = _service.BuildTextReport(Report);
            await File.WriteAllTextAsync(path, txt, new UTF8Encoding(false));
            _showSnackbar(L($"Отчёт сохранён: {Path.GetFileName(path)}", $"Report saved: {Path.GetFileName(path)}"), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
    }

    [RelayCommand]
    private async Task ExportJsonReportAsync()
    {
        if (Report is null) return;
        var path = _fileDialogs.PickSaveJsonPath($"apritweaker-sysinfo-{DateTime.Now:yyyyMMdd-HHmm}.json");
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            var json = _service.BuildJsonReport(Report);
            await File.WriteAllTextAsync(path, json, new UTF8Encoding(false));
            _showSnackbar(L($"JSON-паспорт сохранён: {Path.GetFileName(path)}", $"JSON report saved: {Path.GetFileName(path)}"), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
    }

    public void RefreshLocalizedText()
    {
        UpdateBatteryText();
        OnPropertyChanged(nameof(LiveToggleLabel));
    }

    public void Cleanup() => StopLiveMonitoring();

    private void UpdateBatteryText()
    {
        if (Report is null) return;
        var b = Report.Battery;
        BatterySummaryText = b.HasBattery
            ? L(
                $"{b.DeviceName} · Здоровье: {b.HealthPercent:F1}% (износ {b.WearPercent:F1}%) · {b.FullChargeCapacityMwh} / {b.DesignCapacityMwh} mWh · Циклов: {b.CycleCount}",
                $"{b.DeviceName} · Health: {b.HealthPercent:F1}% (Wear {b.WearPercent:F1}%) · {b.FullChargeCapacityMwh} / {b.DesignCapacityMwh} mWh · Cycles: {b.CycleCount}")
            : L("Аккумулятор не обнаружен (настольный ПК).", "No battery detected (desktop PC).");
    }

    private static string TodayKey() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string GetDailyStatsPath() =>
        Path.Combine(AppDataPaths.GetRootDirectory(), "sensor-daily-stats.json");

    private void LoadTodaySensorStats()
    {
        var today = TodayKey();
        try
        {
            var path = GetDailyStatsPath();
            if (File.Exists(path))
            {
                var loaded = JsonSerializer.Deserialize<SensorDailyStoreFile>(File.ReadAllText(path));
                if (loaded is not null && string.Equals(loaded.DateKey, today, StringComparison.Ordinal))
                {
                    _dailyStore = loaded;
                    return;
                }
            }
        }
        catch { }
        _dailyStore = new SensorDailyStoreFile { DateKey = today };
    }

    private void SaveTodaySensorStats()
    {
        try
        {
            var path = GetDailyStatsPath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, JsonSerializer.Serialize(_dailyStore), new UTF8Encoding(false));
        }
        catch { }
    }
}
