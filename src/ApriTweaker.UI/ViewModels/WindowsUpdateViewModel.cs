using System.Collections.ObjectModel;
using System.Globalization;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class WindowsUpdatePolicyItemViewModel : ObservableObject
{
    private readonly Func<WindowsUpdatePolicyItemViewModel, bool, Task> _onToggled;
    private bool _suppressToggle;

    public string Id { get; }
    public string TitleRu { get; }
    public string TitleEn { get; }
    public string HintRu { get; }
    public string HintEn { get; }
    public string TargetKeyHint { get; }

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;
    public bool IsFullEdition => !ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild;
    public string Title => AppLocalization.Pick(TitleRu, TitleEn);
    public string Hint => AppLocalization.Pick(HintRu, HintEn);

    public WindowsUpdatePolicyItemViewModel(
        string id,
        string titleRu,
        string titleEn,
        string hintRu,
        string hintEn,
        string targetKeyHint,
        Func<WindowsUpdatePolicyItemViewModel, bool, Task> onToggled)
    {
        Id = id;
        TitleRu = titleRu;
        TitleEn = titleEn;
        HintRu = hintRu;
        HintEn = hintEn;
        TargetKeyHint = targetKeyHint;
        _onToggled = onToggled;
    }

    public void SetCheckedSilent(bool value)
    {
        _suppressToggle = true;
        try
        {
            IsEnabled = value;
        }
        finally
        {
            _suppressToggle = false;
        }
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (_suppressToggle) return;
        _ = _onToggled(this, value);
    }

    public void NotifyLocalizedChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Hint));
    }
}

public sealed partial class WindowsUpdateViewModel : ObservableObject
{
    private sealed record StatusSnapshot(
        ServiceStartModeValue? WuauservMode,
        ServiceStartModeValue? UsoMode,
        ServiceStartModeValue? WaasMode,
        DateTimeOffset? PauseExpiryUtc,
        bool NoAutoUpdate,
        bool NoAutoReboot,
        bool ExcludeDrivers,
        bool DisableDriverAutoSearch,
        bool DeferFeature,
        bool DeferQuality,
        bool DisableP2P);

    private const string WuPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
    private const string WuAuPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
    private const string DoPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization";
    private const string UxSettingsKey = @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings";
    private const string DriverSearchingKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching";
    private const string DeviceMetadataKey = @"SOFTWARE\Policies\Microsoft\Windows\Device Metadata";

    private static readonly string[] UpdateServices = ["wuauserv", "UsoSvc", "BITS", "WaaSMedicSvc"];

    private readonly IRegistryAccessor _registry;
    private readonly IServiceAccessor _services;
    private readonly ICommandRunner _commands;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private StatusSnapshot? _lastSnapshot;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;
    public bool IsFullEdition => !ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild;

    [ObservableProperty]
    private string _serviceStatusSummary = "—";

    [ObservableProperty]
    private string _pauseStatusSummary = "—";

    public ObservableCollection<WindowsUpdatePolicyItemViewModel> Policies { get; } = [];

    private bool _hasLoaded;

    public WindowsUpdateViewModel(
        IRegistryAccessor registry,
        IServiceAccessor services,
        ICommandRunner commands,
        Action<string, string?, Action?> showSnackbar)
    {
        _registry = registry;
        _services = services;
        _commands = commands;
        _showSnackbar = showSnackbar;

        InitPolicies();
    }

    public Task EnsureLoadedAsync()
    {
        if (_hasLoaded) return Task.CompletedTask;
        _hasLoaded = true;
        return RefreshStatusAsync();
    }

    private void InitPolicies()
    {
        Policies.Add(new(
            "no-auto-update",
            "Отключить автоматическое обновление (NoAutoUpdate)",
            "Disable automatic updates (NoAutoUpdate)",
            "Останавливает автоматическую фоновую загрузку и установку обновлений Windows.",
            "Stops automatic background downloading and installation of Windows updates.",
            @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoUpdate",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "no-auto-reboot",
            "Запретить автоперезагрузку при работе пользователя",
            "Prevent auto-restart with logged-on users",
            "Windows не будет принудительно перезагружать ПК после обновлений, пока вы работаете.",
            "Prevents Windows from forcing a reboot after updates while a user is signed in.",
            @"HKLM\...\WindowsUpdate\AU\NoAutoRebootWithLoggedOnUsers",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "exclude-drivers",
            "Не устанавливать драйверы через Windows Update",
            "Exclude drivers from Windows Updates",
            "Запрещает Windows Update перезаписывать ваши драйверы GPU, чипсета и устройств.",
            "Prevents Windows Update from overwriting your GPU, chipset, or device drivers.",
            @"HKLM\...\WindowsUpdate\ExcludeWUDriversInQualityUpdate",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "disable-driver-auto-search",
            "Отключить автопоиск и автоустановку драйверов устройств (Home/Pro)",
            "Disable automatic device driver search & install (Home/Pro)",
            "Отключает автоматическую загрузку драйверов и метаданных устройств из Windows Update (работает на Windows Home и Pro).",
            "Disables automatic device driver and metadata downloads from Windows Update (works on Windows Home & Pro).",
            @"HKLM\...\DriverSearching\SearchOrderConfig = 0",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "defer-feature",
            "Отложить обновления функций (24H2/25H2) на 365 дней",
            "Defer feature updates (24H2/25H2) for 365 days",
            "Задерживает крупные ежегодные обновления версии Windows на 1 год.",
            "Defers major annual Windows feature upgrades for 365 days.",
            @"HKLM\...\WindowsUpdate\DeferFeatureUpdatesPeriodInDays",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "defer-quality",
            "Отложить обновления качества (патчи) на 30 дней",
            "Defer quality updates (patches) for 30 days",
            "Задерживает ежемесячные накопительные обновления на 30 дней.",
            "Defers monthly cumulative quality/security patches for 30 days.",
            @"HKLM\...\WindowsUpdate\DeferQualityUpdatesPeriodInDays",
            ApplyPolicyToggleAsync));

        Policies.Add(new(
            "disable-p2p-do",
            "Отключить P2P-раздачу обновлений (Delivery Optimization)",
            "Disable P2P update delivery (Delivery Optimization)",
            "Запрещает скачивание и раздачу обновлений с других ПК в локальной сети и интернете.",
            "Disables peer-to-peer update downloading/uploading (DODownloadMode = 0).",
            @"HKLM\...\DeliveryOptimization\DODownloadMode",
            ApplyPolicyToggleAsync));
    }

    private async Task RunBusyAsync(Func<Task> action, string? errorPrefix = null)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            var msg = string.IsNullOrWhiteSpace(errorPrefix) ? ex.Message : $"{errorPrefix}: {ex.Message}";
            _showSnackbar(msg, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public Task RefreshStatusAsync() => RunBusyAsync(async () =>
    {
        var snap = await Task.Run(ReadStatusSnapshot);
        ApplyStatusSnapshot(snap);
    });

    public void RefreshStatusSilent()
    {
        try
        {
            ApplyStatusSnapshot(ReadStatusSnapshot());
        }
        catch
        {
            // Ignore initial read errors on restricted systems.
        }
    }

    private StatusSnapshot ReadStatusSnapshot()
    {
        var wuauservMode = _services.GetStartMode("wuauserv");
        var usoMode = _services.GetStartMode("UsoSvc");
        var waasMode = _services.GetStartMode("WaaSMedicSvc");

        DateTimeOffset? pauseExpiry = null;
        var expiry = _registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseUpdatesExpiryTime");
        if (expiry.Exists && expiry.Value is string s && !string.IsNullOrWhiteSpace(s) &&
            DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt) &&
            dt > DateTimeOffset.UtcNow)
        {
            pauseExpiry = dt;
        }

        return new StatusSnapshot(
            wuauservMode,
            usoMode,
            waasMode,
            pauseExpiry,
            ReadDword(WuAuPolicyKey, "NoAutoUpdate") == 1,
            ReadDword(WuAuPolicyKey, "NoAutoRebootWithLoggedOnUsers") == 1,
            ReadDword(WuPolicyKey, "ExcludeWUDriversInQualityUpdate") == 1,
            ReadDword(DriverSearchingKey, "SearchOrderConfig") == 0,
            ReadDword(WuPolicyKey, "DeferFeatureUpdates") == 1 && ReadDword(WuPolicyKey, "DeferFeatureUpdatesPeriodInDays") > 0,
            ReadDword(WuPolicyKey, "DeferQualityUpdates") == 1 && ReadDword(WuPolicyKey, "DeferQualityUpdatesPeriodInDays") > 0,
            ReadDword(DoPolicyKey, "DODownloadMode") == 0);
    }

    private void ApplyStatusSnapshot(StatusSnapshot snap)
    {
        _lastSnapshot = snap;
        ServiceStatusSummary = $"wuauserv: {FormatMode(snap.WuauservMode)} | UsoSvc: {FormatMode(snap.UsoMode)} | WaaSMedicSvc: {FormatMode(snap.WaasMode)}";
        PauseStatusSummary = snap.PauseExpiryUtc is { } dt && dt > DateTimeOffset.UtcNow
            ? AppLocalization.Pick(
                $"Обновления на паузе до {dt.ToLocalTime():dd.MM.yyyy}",
                $"Updates paused until {dt.ToLocalTime():yyyy-MM-dd}")
            : AppLocalization.Pick("Пауза не активна", "No active pause");

        SetPolicySilent("no-auto-update", snap.NoAutoUpdate);
        SetPolicySilent("no-auto-reboot", snap.NoAutoReboot);
        SetPolicySilent("exclude-drivers", snap.ExcludeDrivers);
        SetPolicySilent("disable-driver-auto-search", snap.DisableDriverAutoSearch);
        SetPolicySilent("defer-feature", snap.DeferFeature);
        SetPolicySilent("defer-quality", snap.DeferQuality);
        SetPolicySilent("disable-p2p-do", snap.DisableP2P);
    }

    private void SetPolicySilent(string id, bool value) =>
        Policies.FirstOrDefault(p => p.Id == id)?.SetCheckedSilent(value);

    private int? ReadDword(string subKey, string valueName)
    {
        var res = _registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, subKey, valueName);
        if (!res.Exists || res.Value is null) return null;
        return int.TryParse(Convert.ToString(res.Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static string FormatMode(ServiceStartModeValue? mode) => mode switch
    {
        ServiceStartModeValue.Automatic => AppLocalization.Pick("Авто", "Auto"),
        ServiceStartModeValue.Manual => AppLocalization.Pick("Вручную", "Manual"),
        ServiceStartModeValue.Disabled => AppLocalization.Pick("Отключена", "Disabled"),
        _ => "—"
    };

    private async Task ApplyPolicyToggleAsync(WindowsUpdatePolicyItemViewModel item, bool enable)
    {
        if (item.IsBusy || IsBusy)
        {
            item.SetCheckedSilent(!enable);
            return;
        }

        item.IsBusy = true;
        try
        {
            await Task.Run(() =>
            {
                switch (item.Id)
                {
                    case "no-auto-update":
                        SetOrDeleteDword(WuAuPolicyKey, "NoAutoUpdate", enable ? 1 : null);
                        break;
                    case "no-auto-reboot":
                        SetOrDeleteDword(WuAuPolicyKey, "NoAutoRebootWithLoggedOnUsers", enable ? 1 : null);
                        break;
                    case "exclude-drivers":
                        SetOrDeleteDword(WuPolicyKey, "ExcludeWUDriversInQualityUpdate", enable ? 1 : null);
                        break;
                    case "disable-driver-auto-search":
                        SetOrDeleteDword(DriverSearchingKey, "SearchOrderConfig", enable ? 0 : 1);
                        SetOrDeleteDword(DeviceMetadataKey, "PreventDeviceMetadataFromNetwork", enable ? 1 : null);
                        break;
                    case "defer-feature":
                        SetOrDeleteDword(WuPolicyKey, "DeferFeatureUpdates", enable ? 1 : null);
                        SetOrDeleteDword(WuPolicyKey, "DeferFeatureUpdatesPeriodInDays", enable ? 365 : null);
                        break;
                    case "defer-quality":
                        SetOrDeleteDword(WuPolicyKey, "DeferQualityUpdates", enable ? 1 : null);
                        SetOrDeleteDword(WuPolicyKey, "DeferQualityUpdatesPeriodInDays", enable ? 30 : null);
                        break;
                    case "disable-p2p-do":
                        SetOrDeleteDword(DoPolicyKey, "DODownloadMode", enable ? 0 : null);
                        break;
                }
            });

            _lastSnapshot = await Task.Run(ReadStatusSnapshot);
            _showSnackbar(
                enable
                    ? AppLocalization.Pick($"Включено: {item.Title}", $"Enabled: {item.Title}")
                    : AppLocalization.Pick($"Отключено: {item.Title}", $"Disabled: {item.Title}"),
                null,
                null);
        }
        catch (Exception ex)
        {
            item.SetCheckedSilent(!enable);
            _showSnackbar(
                AppLocalization.Pick($"Ошибка применения политики (нужны права администратора): {ex.Message}", $"Failed to apply policy (Admin required): {ex.Message}"),
                null,
                null);
        }
        finally
        {
            item.IsBusy = false;
        }
    }

    private void SetOrDeleteDword(string subKey, string valueName, int? value)
    {
        if (value.HasValue)
        {
            _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, subKey, valueName, RegistryDataType.DWord, value.Value);
        }
        else
        {
            _registry.DeleteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, subKey, valueName);
        }
    }

    [RelayCommand]
    private Task PauseUpdatesDaysAsync(string? daysText)
    {
        if (!int.TryParse(daysText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) || days <= 0)
        {
            return Task.CompletedTask;
        }

        return RunBusyAsync(async () =>
        {
            var snap = await Task.Run(() =>
            {
                var now = DateTimeOffset.UtcNow;
                var expiry = now.AddDays(days);
                var startStr = now.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
                var expiryStr = expiry.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

                if (days > 35)
                {
                    _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "FlightSettingsMaxPauseDays", RegistryDataType.DWord, Math.Max(days + 30, 3650));
                }

                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseUpdatesStartTime", RegistryDataType.String, startStr);
                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseUpdatesExpiryTime", RegistryDataType.String, expiryStr);
                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseFeatureUpdatesStartTime", RegistryDataType.String, startStr);
                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseFeatureUpdatesEndTime", RegistryDataType.String, expiryStr);
                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseQualityUpdatesStartTime", RegistryDataType.String, startStr);
                _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, "PauseQualityUpdatesEndTime", RegistryDataType.String, expiryStr);
                return ReadStatusSnapshot();
            });

            ApplyStatusSnapshot(snap);
            _showSnackbar(
                AppLocalization.Pick($"Обновления Windows отложены на {days} дн.", $"Windows Updates paused for {days} days."),
                null,
                null);
        }, AppLocalization.Pick("Не удалось поставить на паузу", "Failed to pause updates"));
    }

    [RelayCommand]
    private Task ClearPauseAsync() => RunBusyAsync(async () =>
    {
        var snap = await Task.Run(() =>
        {
            ClearPauseRegistryKeys();
            return ReadStatusSnapshot();
        });
        ApplyStatusSnapshot(snap);
        _showSnackbar(
            AppLocalization.Pick("Пауза обновлений снята.", "Windows Update pause cleared."),
            null,
            null);
    });

    private void ClearPauseRegistryKeys()
    {
        string[] names =
        [
            "FlightSettingsMaxPauseDays",
            "PauseUpdatesStartTime",
            "PauseUpdatesExpiryTime",
            "PauseFeatureUpdatesStartTime",
            "PauseFeatureUpdatesEndTime",
            "PauseQualityUpdatesStartTime",
            "PauseQualityUpdatesEndTime"
        ];
        foreach (var name in names)
        {
            _registry.DeleteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, UxSettingsKey, name);
        }
    }

    [RelayCommand]
    private Task StopUpdateServicesAsync() => RunBusyAsync(async () =>
    {
        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            _showSnackbar(AppLocalization.Pick("Недоступно в Microsoft Store Edition.", "Unavailable in Microsoft Store Edition."), null, null);
            return;
        }
        foreach (var svc in new[] { "wuauserv", "UsoSvc", "BITS" })
        {
            var (code, stdout, stderr) = await _commands.RunExecutableAsync("sc.exe", ["stop", svc]);
            // 0 = stopped, 1062 = already not started
            if (code is not (0 or 1062))
            {
                var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
                throw new InvalidOperationException($"sc stop {svc} failed (exit {code}): {detail}".Trim());
            }
        }
        var snap = await Task.Run(ReadStatusSnapshot);
        ApplyStatusSnapshot(snap);
        _showSnackbar(
            AppLocalization.Pick("Службы Windows Update временно остановлены.", "Windows Update services stopped."),
            null,
            null);
    });

    [RelayCommand]
    private Task DisableUpdatesCompletelyAsync() => RunBusyAsync(async () =>
    {
        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            _showSnackbar(AppLocalization.Pick("Недоступно в Microsoft Store Edition.", "Unavailable in Microsoft Store Edition."), null, null);
            return;
        }
        var protectedWarnings = new List<string>();
        foreach (var svc in UpdateServices)
        {
            if (await Task.Run(() => _services.Exists(svc)))
            {
                try
                {
                    await _services.SetStartModeAsync(svc, ServiceStartModeValue.Disabled);
                }
                catch (Exception ex) when (string.Equals(svc, "WaaSMedicSvc", StringComparison.OrdinalIgnoreCase))
                {
                    protectedWarnings.Add($"{svc}: {ex.Message}");
                }
            }
        }
        var snap = await Task.Run(() =>
        {
            _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, WuAuPolicyKey, "NoAutoUpdate", RegistryDataType.DWord, 1);
            return ReadStatusSnapshot();
        });
        ApplyStatusSnapshot(snap);
        var msg = protectedWarnings.Count == 0
            ? AppLocalization.Pick("Службы Windows Update отключены (wuauserv, UsoSvc, BITS, WaaSMedicSvc).", "Windows Update services disabled (wuauserv, UsoSvc, BITS, WaaSMedicSvc).")
            : AppLocalization.Pick(
                "Основные службы и политика Windows Update отключены (WaaSMedicSvc защищена системой).",
                "Core Windows Update services & policy disabled (WaaSMedicSvc is protected by Windows).");
        _showSnackbar(msg, null, null);
    }, AppLocalization.Pick("Не удалось отключить службы (нужны права администратора)", "Failed to disable update services (Admin required)"));

    [RelayCommand]
    private Task EnableUpdatesDefaultAsync() => RunBusyAsync(async () =>
    {
        var protectedWarnings = new List<string>();
        foreach (var svc in UpdateServices)
        {
            if (await Task.Run(() => _services.Exists(svc)))
            {
                try
                {
                    await _services.SetStartModeAsync(svc, ServiceStartModeValue.Manual);
                }
                catch (Exception ex) when (string.Equals(svc, "WaaSMedicSvc", StringComparison.OrdinalIgnoreCase))
                {
                    protectedWarnings.Add($"{svc}: {ex.Message}");
                }
            }
        }
        var snap = await Task.Run(() =>
        {
            SetOrDeleteDword(WuAuPolicyKey, "NoAutoUpdate", null);
            ClearPauseRegistryKeys();
            return ReadStatusSnapshot();
        });
        ApplyStatusSnapshot(snap);
        var msg = protectedWarnings.Count == 0
            ? AppLocalization.Pick("Службы Windows Update возвращены в стандартный режим.", "Windows Update services restored to default.")
            : AppLocalization.Pick(
                "Основные службы и политики Windows Update восстановлены (WaaSMedicSvc защищена системой).",
                "Core Windows Update services & policies restored (WaaSMedicSvc is protected by Windows).");
        _showSnackbar(msg, null, null);
    });

    [RelayCommand]
    private void OpenExternalRepo(string? url) =>
        ShellLaunchHelper.OpenTarget(url, msg => _showSnackbar(msg, null, null), requireHttps: true);

    public void RefreshLocalizedText()
    {
        foreach (var p in Policies)
        {
            p.NotifyLocalizedChanged();
        }
        if (_lastSnapshot is not null)
        {
            ApplyStatusSnapshot(_lastSnapshot);
        }
    }
}
