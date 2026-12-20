using System.IO;
using System.Text;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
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

public sealed partial class SystemInfoViewModel : ObservableObject
{
    private readonly ISystemInfoService _service;
    private readonly IFileDialogService _fileDialogs;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private CancellationTokenSource? _liveCts;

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
        ? L("Остановить Live ●", "Stop Live ●")
        : L("Запустить Live", "Start Live");

    [ObservableProperty]
    private LiveSensorSnapshot? _liveSensors;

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
    public BulkObservableCollection<DiskTempDisplayItem> LiveDiskTemps { get; } = [];

    public SystemInfoViewModel(
        ISystemInfoService service,
        IFileDialogService fileDialogs,
        Action<string, string?, Action?> showSnackbar)
    {
        _service = service;
        _fileDialogs = fileDialogs;
        _showSnackbar = showSnackbar;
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

        if (ActiveTab == SystemInfoTab.Sensors && LiveSensors is null && !IsLiveMonitoring)
        {
            _ = ReadSingleSensorSnapshotAsync();
        }
    }

    private async Task ReadSingleSensorSnapshotAsync()
    {
        try
        {
            var snap = await _service.ReadLiveSensorsAsync();
            LiveSensors = snap;
            LiveDiskTemps.ReplaceAll(snap.DiskTemperatures.Select(d =>
                new DiskTempDisplayItem(d.DiskName, d.TempC.HasValue ? $"{d.TempC.Value} °C" : "—")).ToList());
        }
        catch { }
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
        if (IsLiveMonitoring)
        {
            StopLiveMonitoring();
            return;
        }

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
                LiveDiskTemps.ReplaceAll(snap.DiskTemperatures.Select(d =>
                    new DiskTempDisplayItem(d.DiskName, d.TempC.HasValue ? $"{d.TempC.Value} °C" : "—")).ToList());
                await Task.Delay(2000, ct);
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
}
