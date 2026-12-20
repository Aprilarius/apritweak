using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public enum CommandPaletteItemKind
{
    Navigation,
    Preset,
    Tool,
    Tweak
}

public sealed record CommandPaletteItem(
    CommandPaletteItemKind Kind,
    string Badge,
    string Title,
    string Subtitle,
    string SearchKeywords,
    Action ExecuteAction);

public sealed partial class MainViewModel
{
    // =========================================================================
    // US4: Custom Tweak Studio (Visual Builder)
    // =========================================================================

    [ObservableProperty]
    private bool _isCustomTweakStudioOpen;

    [ObservableProperty]
    private string _studioId = "custom-my-tweak";

    [ObservableProperty]
    private string _studioTitle = string.Empty;

    [ObservableProperty]
    private string _studioDescription = string.Empty;

    [ObservableProperty]
    private TweakCategory _studioCategory = TweakCategory.System;

    [ObservableProperty]
    private TweakRiskLevel _studioRisk = TweakRiskLevel.Safe;

    [ObservableProperty]
    private RegistryHiveKind _studioHive = RegistryHiveKind.CurrentUser;

    [ObservableProperty]
    private string _studioSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    [ObservableProperty]
    private string _studioValueName = string.Empty;

    [ObservableProperty]
    private RegistryDataType _studioValueType = RegistryDataType.DWord;

    [ObservableProperty]
    private string _studioAppliedValue = "1";

    [ObservableProperty]
    private string _studioDefaultValue = "0";

    [ObservableProperty]
    private bool _studioRequiresExplorerRestart;

    [ObservableProperty]
    private string _studioError = string.Empty;

    public IReadOnlyList<TweakCategory> StudioCategories { get; } = Enum.GetValues<TweakCategory>();
    public IReadOnlyList<TweakRiskLevel> StudioRiskLevels { get; } = Enum.GetValues<TweakRiskLevel>();
    public IReadOnlyList<RegistryHiveKind> StudioHives { get; } = [RegistryHiveKind.CurrentUser, RegistryHiveKind.LocalMachine];
    public IReadOnlyList<RegistryDataType> StudioValueTypes { get; } = [RegistryDataType.DWord, RegistryDataType.String, RegistryDataType.QWord];

    [RelayCommand]
    private void OpenCustomTweakStudio()
    {
        StudioId = $"custom-tweak-{DateTime.Now:HHmmss}";
        StudioTitle = string.Empty;
        StudioDescription = string.Empty;
        StudioValueName = string.Empty;
        StudioAppliedValue = "1";
        StudioDefaultValue = "0";
        StudioError = string.Empty;
        IsCustomTweakStudioOpen = true;
    }

    [RelayCommand]
    private void CloseCustomTweakStudio()
    {
        IsCustomTweakStudioOpen = false;
        StudioError = string.Empty;
    }

    [RelayCommand]
    private async Task SaveCustomTweakAsync()
    {
        var (ok, json, error) = BuildCustomTweakJson();
        if (!ok || json is null)
        {
            StudioError = error ?? L("Проверьте заполненные поля.", "Please check input fields.");
            return;
        }

        var dir = Path.Combine(AppDataPaths.GetRootDirectory(), "CustomTweaks");
        var tempVerifyDir = Path.Combine(Path.GetTempPath(), $"ApriTweakerVerify_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempVerifyDir);
            var verifyFile = Path.Combine(tempVerifyDir, "verify.json");
            await File.WriteAllTextAsync(verifyFile, json, new UTF8Encoding(false));

            var reservedIds = _catalog.Select(t => t.Id);
            var (loaded, warnings) = CustomTweakLoader.LoadFromDirectory(tempVerifyDir, reservedIds);
            if (loaded.Count == 0)
            {
                StudioError = warnings.Count > 0 ? warnings[0] : L("Твик не прошёл проверку безопасности.", "Tweak failed safety validation.");
                return;
            }

            Directory.CreateDirectory(dir);
            var safeFileName = UnsafeFileNameCharsRegex().Replace(StudioId.Trim(), "_") + ".json";
            var targetFile = Path.Combine(dir, safeFileName);
            await File.WriteAllTextAsync(targetFile, json, new UTF8Encoding(false));

            IsCustomTweakStudioOpen = false;
            StudioError = string.Empty;
            await ReloadCustomTweaksInternalAsync(dir);
            ShowSnackbar(L($"Пользовательский твик «{StudioTitle.Trim()}» добавлен.", $"Custom tweak \"{StudioTitle.Trim()}\" added."), null, null);
        }
        catch (Exception ex)
        {
            StudioError = ex.Message;
        }
        finally
        {
            try { if (Directory.Exists(tempVerifyDir)) Directory.Delete(tempVerifyDir, recursive: true); } catch { }
        }
    }

    public (bool Success, string? Json, string? Error) BuildCustomTweakJson()
    {
        var id = (StudioId ?? string.Empty).Trim();
        var title = (StudioTitle ?? string.Empty).Trim();
        var subKey = (StudioSubKey ?? string.Empty).Trim().TrimStart('\\');
        var valName = (StudioValueName ?? string.Empty).Trim();
        var appliedRaw = (StudioAppliedValue ?? string.Empty).Trim();
        var defaultRaw = (StudioDefaultValue ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(id) || !StudioIdRegex().IsMatch(id))
            return (false, null, L("ID должен содержать 3–60 латинских букв, цифр или дефисов.", "ID must be 3–60 ASCII letters, digits, or hyphens."));
        if (_catalog.Any(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)))
            return (false, null, L($"Твик с ID «{id}» уже существует в каталоге.", $"A tweak with ID \"{id}\" already exists in the catalog."));
        if (string.IsNullOrWhiteSpace(title))
            return (false, null, L("Укажите название твика.", "Enter a tweak title."));
        if (string.IsNullOrWhiteSpace(subKey))
            return (false, null, L("Укажите путь подраздела реестра (SubKey).", "Enter a registry SubKey path."));
        if (string.IsNullOrWhiteSpace(valName))
            return (false, null, L("Укажите имя параметра реестра (ValueName).", "Enter a registry ValueName."));
        if (string.IsNullOrWhiteSpace(appliedRaw))
            return (false, null, L("Укажите применяемое значение (AppliedValue).", "Enter an AppliedValue."));

        object appliedObj;
        object? defaultObj = null;
        if (StudioValueType == RegistryDataType.DWord)
        {
            if (!int.TryParse(appliedRaw, out var aInt))
                return (false, null, L("AppliedValue должно быть целым числом (DWord).", "AppliedValue must be a 32-bit integer (DWord)."));
            appliedObj = aInt;
            if (!string.IsNullOrWhiteSpace(defaultRaw))
            {
                if (!int.TryParse(defaultRaw, out var dInt))
                    return (false, null, L("DefaultValue должно быть целым числом (DWord) или пустым.", "DefaultValue must be a 32-bit integer (DWord) or empty."));
                defaultObj = dInt;
            }
        }
        else if (StudioValueType == RegistryDataType.QWord)
        {
            if (!long.TryParse(appliedRaw, out var aLong))
                return (false, null, L("AppliedValue должно быть 64-битным числом (QWord).", "AppliedValue must be a 64-bit integer (QWord)."));
            appliedObj = aLong;
            if (!string.IsNullOrWhiteSpace(defaultRaw))
            {
                if (!long.TryParse(defaultRaw, out var dLong))
                    return (false, null, L("DefaultValue должно быть 64-битным числом (QWord) или пустым.", "DefaultValue must be a 64-bit integer (QWord) or empty."));
                defaultObj = dLong;
            }
        }
        else
        {
            appliedObj = appliedRaw;
            if (!string.IsNullOrWhiteSpace(defaultRaw)) defaultObj = defaultRaw;
        }

        if (defaultObj is not null && Equals(appliedObj, defaultObj))
            return (false, null, L("AppliedValue и DefaultValue не должны совпадать.", "AppliedValue and DefaultValue must be different."));

        var flags = TweakImpactFlags.None;
        if (StudioHive == RegistryHiveKind.LocalMachine) flags |= TweakImpactFlags.RequiresAdmin;
        if (StudioRequiresExplorerRestart) flags |= TweakImpactFlags.RequiresExplorerRestart;

        var payload = new[]
        {
            new
            {
                Id = id,
                Title = title,
                Description = string.IsNullOrWhiteSpace(StudioDescription) ? title : StudioDescription.Trim(),
                Category = StudioCategory.ToString(),
                Subcategory = "Custom JSON",
                RiskLevel = StudioRisk.ToString(),
                ImpactFlags = flags.ToString(),
                Tags = new[] { "custom", StudioCategory.ToString().ToLowerInvariant() },
                Operations = new[]
                {
                    new
                    {
                        Kind = "Registry",
                        Hive = StudioHive.ToString(),
                        SubKey = subKey,
                        ValueName = valName,
                        ValueType = StudioValueType.ToString(),
                        AppliedValue = appliedObj,
                        DefaultValue = defaultObj
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(payload, JsonDefaults.Indented);
        return (true, json, null);
    }

    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{2,60}$", RegexOptions.IgnoreCase)]
    private static partial Regex StudioIdRegex();

    [GeneratedRegex(@"[^A-Za-z0-9._-]")]
    private static partial Regex UnsafeFileNameCharsRegex();

    // =========================================================================
    // US4: Unified Deployment Script (Tweaks + Winget Apps)
    // =========================================================================

    [RelayCommand]
    private async Task ExportDeploymentScriptAsync()
    {
        var appliedTweaks = AllTweakItems
            .Where(t => t.IsApplied)
            .Select(t => t.Definition)
            .ToList();

        var installedWingetIds = Toolbox.WingetApps
            .Where(w => w.IsInstalled)
            .Select(w => w.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (appliedTweaks.Count == 0 && installedWingetIds.Count == 0)
        {
            ShowSnackbar(
                L("Нет активных твиков и обнаруженных Winget-приложений для Deployment-скрипта.",
                  "No applied tweaks or detected Winget apps available for deployment script."),
                null,
                null);
            return;
        }

        var path = _fileDialogs.PickSavePs1Path($"apritweaker-deploy-{DateTime.Now:yyyyMMdd}.ps1");
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            var script = BuildDeploymentPowerShellScript(appliedTweaks, installedWingetIds);
            await File.WriteAllTextAsync(path, script, new UTF8Encoding(false));
            ShowSnackbar(
                L($"Сохранён Deployment-скрипт ({appliedTweaks.Count} твиков, {installedWingetIds.Count} Winget-приложений).",
                  $"Deployment script saved ({appliedTweaks.Count} tweaks, {installedWingetIds.Count} Winget apps)."),
                null,
                null);
        }
        catch (Exception ex)
        {
            ShowSnackbar(L($"Ошибка экспорта: {ex.Message}", $"Export failed: {ex.Message}"), null, null);
        }
    }

    public static string BuildDeploymentPowerShellScript(
        IEnumerable<TweakDefinition> tweaks,
        IEnumerable<string> wingetPackageIds)
    {
        var tweakList = tweaks.ToList();
        var wingetList = wingetPackageIds
            .Where(ToolboxServices.IsValidWingetId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("# =============================================================================");
        sb.AppendLine("# ApriTweaker Unified Windows Deployment Script (Tweaks + Winget Apps)");
        sb.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"# Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("# =============================================================================");
        if (tweakList.Any(t => t.RequiresAdmin))
        {
            sb.AppendLine("#Requires -RunAsAdministrator");
        }
        sb.AppendLine("$ErrorActionPreference = 'Continue'");
        sb.AppendLine();

        if (tweakList.Count > 0)
        {
            sb.AppendLine($"Write-Host '=== Applying {tweakList.Count} ApriTweaker tweaks ===' -ForegroundColor Cyan");
            foreach (var tweak in tweakList)
            {
                PowerShellHelper.AppendTweakOperations(sb, tweak, isRollback: false);
            }
        }

        if (wingetList.Count > 0)
        {
            sb.AppendLine($"Write-Host '=== Installing {wingetList.Count} Winget packages ===' -ForegroundColor Cyan");
            sb.AppendLine("$wingetCmd = Get-Command winget -ErrorAction SilentlyContinue");
            sb.AppendLine("if ($null -eq $wingetCmd) {");
            sb.AppendLine("    Write-Warning 'winget.exe not found. Skipping application installation.'");
            sb.AppendLine("} else {");
            foreach (var pkg in wingetList)
            {
                var safePkg = PowerShellHelper.EscapeSingleQuoted(pkg);
                sb.AppendLine($"    Write-Host 'Installing {safePkg}...' -ForegroundColor Gray");
                sb.AppendLine($"    winget install --id '{safePkg}' -e --silent --accept-package-agreements --accept-source-agreements");
            }
            sb.AppendLine("}");
            sb.AppendLine();
        }

        if (tweakList.Any(t => t.RequiresExplorerRestart))
        {
            sb.AppendLine("Write-Host 'Restarting Windows Explorer...' -ForegroundColor Yellow");
            sb.AppendLine("Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue");
        }

        sb.AppendLine("Write-Host 'ApriTweaker deployment complete!' -ForegroundColor Green");
        return sb.ToString();
    }

    // =========================================================================
    // US5: Global Command Palette (Ctrl + K)
    // =========================================================================

    [ObservableProperty]
    private bool _isCommandPaletteOpen;

    [ObservableProperty]
    private string _commandPaletteQuery = string.Empty;

    [ObservableProperty]
    private CommandPaletteItem? _selectedPaletteItem;

    public BulkObservableCollection<CommandPaletteItem> FilteredPaletteItems { get; } = [];
    private List<CommandPaletteItem> _allPaletteItems = [];
    private (string Lang, int TweakCount, int PresetCount) _paletteCacheKey;

    partial void OnCommandPaletteQueryChanged(string value) => FilterCommandPalette();

    [RelayCommand]
    public void OpenCommandPalette()
    {
        BuildCommandPaletteIndex();
        CommandPaletteQuery = string.Empty;
        FilterCommandPalette();
        IsCommandPaletteOpen = true;
    }

    [RelayCommand]
    public void CloseCommandPalette()
    {
        IsCommandPaletteOpen = false;
    }

    [RelayCommand]
    public void ExecutePaletteItem(CommandPaletteItem? item)
    {
        var target = item ?? SelectedPaletteItem ?? FilteredPaletteItems.FirstOrDefault();
        if (target is null) return;
        IsCommandPaletteOpen = false;
        target.ExecuteAction();
    }

    public void MovePaletteSelection(int delta)
    {
        if (FilteredPaletteItems.Count == 0) return;
        var currentIdx = SelectedPaletteItem is null ? -1 : FilteredPaletteItems.IndexOf(SelectedPaletteItem);
        var nextIdx = currentIdx < 0
            ? (delta > 0 ? 0 : FilteredPaletteItems.Count - 1)
            : Math.Clamp(currentIdx + delta, 0, FilteredPaletteItems.Count - 1);
        SelectedPaletteItem = FilteredPaletteItems[nextIdx];
    }

    private void BuildCommandPaletteIndex()
    {
        var cacheKey = (Theme.AppLocalization.CurrentLanguage, AllTweakItems.Count, Presets.Count);
        if (_allPaletteItems.Count > 0 && _paletteCacheKey == cacheKey)
            return;

        var items = new List<CommandPaletteItem>(AllTweakItems.Count + Presets.Count + 20);

        void AddNav(string titleRu, string titleEn, string keywords, NavSection sec) =>
            items.Add(new CommandPaletteItem(
                CommandPaletteItemKind.Navigation,
                L("Раздел", "Section"),
                L(titleRu, titleEn),
                L("Перейти к разделу", "Navigate to section"),
                $"{titleRu} {titleEn} {keywords}",
                () => NavigateCommand.Execute(sec)));

        AddNav("Обзор", "Dashboard", "home overview summary", NavSection.Dashboard);
        AddNav("Твики", "Tweaks", "catalog registry system", NavSection.Tweaks);
        AddNav("Деблоат", "Debloat", "appx win32 onedrive edge", NavSection.Debloat);
        AddNav("Сеть и DNS", "Network & DNS", "dns hosts ports firewall ping", NavSection.NetworkDns);
        AddNav("Утилиты", "Toolbox", "sfc dism cleaner startup services tasks drivers bsod", NavSection.Toolbox);
        AddNav("Бэкапы и история", "Backups & History", "restore revert audit", NavSection.Backups);
        if (!AppBuildInfo.IsStoreBuild)
        {
            AddNav("Защитник Windows", "Windows Defender", "achilles defendnot defender", NavSection.DefenderSettings);
        }
        AddNav("Обновления Windows", "Windows Update", "wu pause wuauserv", NavSection.WindowsUpdate);
        AddNav("Темы Windows", "Windows Themes", "themes secureuxtheme msstyles studio wallpaper", NavSection.Themes);
        AddNav("FLBTWEAKS", "FLBTWEAKS", "flb panther flibustier telemetry uac pagefile menu", NavSection.FlbTweaks);
        AddNav("О системе", "System Info", "hwinfo crystaldiskinfo cpu ram gpu smart disk bios motherboard sensors", NavSection.SystemInfo);
        AddNav("Тема M3", "Appearance", "theme dark light accent language", NavSection.Appearance);

        void AddTool(string titleRu, string titleEn, string keywords, Action action) =>
            items.Add(new CommandPaletteItem(
                CommandPaletteItemKind.Tool,
                L("Утилита", "Tool"),
                L(titleRu, titleEn),
                L("Открыть инструмент", "Open tool"),
                $"{titleRu} {titleEn} {keywords}",
                action));

        AddTool("Инспектор портов (TCP/UDP)", "Ports & Connections Inspector", "netstat tcp udp port pid", () => { NavigateCommand.Execute(NavSection.NetworkDns); Toolbox.SelectNetworkTabCommand.Execute(NetworkTab.Ports); });
        AddTool("Блокировщик Брандмауэра", "Windows Firewall App Blocker", "firewall block exe netsh", () => { NavigateCommand.Execute(NavSection.NetworkDns); Toolbox.SelectNetworkTabCommand.Execute(NetworkTab.Firewall); });
        AddTool("Сетевая диагностика (Ping/Tracert)", "Network Diagnostics (Ping/Tracert)", "ping tracert tcp reset winsock", () => { NavigateCommand.Execute(NavSection.NetworkDns); Toolbox.SelectNetworkTabCommand.Execute(NetworkTab.Diagnostics); });
        AddTool("Планировщик задач", "Scheduled Tasks Inspector", "tasks scheduler telemetry", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.ScheduledTasks); });
        AddTool("Менеджер и бэкап драйверов", "Driver Store Manager & Backup", "pnputil drivers oem inf backup", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.Drivers); });
        AddTool("Сбои и дампы BSOD", "Crash Events & Minidump Viewer", "bsod crash event log minidump", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.EventLogs); });
        AddTool("Менеджер контекстного меню ПКМ", "Context Menu Manager (Shell/ShellEx)", "context menu shell shellex right click", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.ContextMenu); });
        AddTool("Анализатор места на диске", "Disk Space Analyzer", "disk space folders size storage", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.DiskAnalyzer); });
        AddTool("Здоровье батареи и PCIe MSI-Mode", "Battery Health & PCIe MSI-Mode", "battery wear cycle msi mode gpu pci", () => { NavigateCommand.Execute(NavSection.Toolbox); Toolbox.SelectTabCommand.Execute(ToolboxTab.Hardware); });
        AddTool("Конструктор кастомных твиков", "Custom Tweak Studio", "create custom json tweak builder", () => { NavigateCommand.Execute(NavSection.Tweaks); OpenCustomTweakStudioCommand.Execute(null); });
        AddTool("Экспорт Deployment-скрипта (Твики + Winget)", "Export Deployment Script (Tweaks + Winget)", "deploy ps1 winget export", () => _ = ExportDeploymentScriptAsync());

        foreach (var preset in Presets)
        {
            var captured = preset;
            items.Add(new CommandPaletteItem(
                CommandPaletteItemKind.Preset,
                L("Пресет", "Preset"),
                captured.Name,
                captured.Description,
                $"{captured.Id} {captured.Name} {captured.Description}",
                () => OpenPresetPreviewCommand.Execute(captured)));
        }

        foreach (var tweak in AllTweakItems)
        {
            var captured = tweak;
            items.Add(new CommandPaletteItem(
                CommandPaletteItemKind.Tweak,
                L("Твик", "Tweak"),
                captured.Title,
                $"{captured.Subcategory} · {captured.Id}",
                $"{captured.Id} {captured.Title} {captured.Description} {captured.Subcategory} {string.Join(' ', captured.Definition.Tags)}",
                () =>
                {
                    SelectedCategory = null;
                    SearchQuery = captured.Title;
                    ActiveSection = NavSection.Tweaks;
                }));
        }

        _allPaletteItems = items;
        _paletteCacheKey = cacheKey;
    }

    public void FilterCommandPalette()
    {
        var q = (CommandPaletteQuery ?? string.Empty).Trim();

        IEnumerable<CommandPaletteItem> matches = string.IsNullOrEmpty(q)
            ? _allPaletteItems.Where(i => i.Kind != CommandPaletteItemKind.Tweak).Take(20)
            : _allPaletteItems.Where(i =>
                i.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                || i.SearchKeywords.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(30);

        FilteredPaletteItems.ReplaceAll(matches);
        SelectedPaletteItem = FilteredPaletteItems.FirstOrDefault();
    }
}
