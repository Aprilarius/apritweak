using System.Runtime.ExceptionServices;
using System.Text.RegularExpressions;
using System.Windows;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Operations;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using ApriTweaker.UI.ViewModels;

namespace ApriTweaker.Tests;

[Collection("AppState")]
public sealed class ViewModelAndThemeTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly List<MainViewModel> _createdViewModels = [];

    public ViewModelAndThemeTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ApriTweakerVmTests_" + Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        foreach (var vm in _createdViewModels)
        {
            vm.Cleanup();
        }
        AppLocalization.ApplyLanguage("ru");
        TweakCatalog.GetAll(Path.Combine(_tempRoot, "__empty_custom"));
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private MainViewModel TrackVm(MainViewModel vm)
    {
        _createdViewModels.Add(vm);
        return vm;
    }

    [Fact]
    public void M3ThemeService_AppliesAllTokensToResourceDictionary()
    {
        var registry = new StubRegistryAccessor();
        var service = new M3ThemeService(registry, _tempRoot);
        var dict = new ResourceDictionary();

        service.ApplyToApplication(dict);

        string[] expectedKeys =
        [
            "M3PrimaryBrush", "M3OnPrimaryBrush", "M3PrimaryContainerBrush", "M3OnPrimaryContainerBrush",
            "M3SecondaryBrush", "M3SecondaryContainerBrush", "M3OnSecondaryContainerBrush",
            "M3TertiaryBrush", "M3TertiaryContainerBrush", "M3OnTertiaryContainerBrush",
            "M3SurfaceBrush", "M3SurfaceContainerLowestBrush", "M3SurfaceContainerLowBrush",
            "M3SurfaceContainerBrush", "M3SurfaceContainerHighBrush", "M3SurfaceContainerHighestBrush",
            "M3OnSurfaceBrush", "M3OnSurfaceVariantBrush", "M3OutlineBrush", "M3OutlineVariantBrush",
            "M3ErrorBrush", "M3OnErrorBrush", "M3ErrorContainerBrush", "M3OnErrorContainerBrush",
            "M3SuccessBrush", "M3WarningBrush", "M3HoverOverlayBrush", "M3PressedOverlayBrush",
            "M3OnPrimaryHoverBrush", "M3OnPrimaryPressedBrush", "M3ModalBackdropBrush"
        ];
        foreach (var key in expectedKeys)
        {
            Assert.True(dict.Contains(key), $"Missing brush token '{key}'.");
        }
    }

    [Fact]
    public void MainViewModel_SearchAndCategoryFilter_WorkCorrectly()
    {
        var registry = new StubRegistryAccessor();
        var services = new StubServiceAccessor();
        var tasks = new StubTaskAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, services, tasks, runner, backups, audit, osBuildOverride: 26100);
        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(registry, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot)));

        Assert.Equal(TweakCatalog.GetAll().Count, vm.FilteredTweakItems.Count);

        vm.SearchQuery = "Copilot";
        Assert.Equal(NavSection.Tweaks, vm.ActiveSection);
        Assert.NotEmpty(vm.FilteredTweakItems);
        Assert.All(vm.FilteredTweakItems, item => Assert.True(item.MatchesQuery("Copilot")));

        vm.ClearSearchCommand.Execute(null);
        vm.SelectCategoryCommand.Execute(TweakCategory.Privacy);
        Assert.All(vm.FilteredTweakItems, item => Assert.Equal(TweakCategory.Privacy, item.Category));

        vm.OpenPresetPreviewCommand.Execute(vm.Presets[0]);
        Assert.True(vm.IsPresetPreviewOpen);
        Assert.NotEmpty(vm.PresetPreviewItems);
        vm.CancelPresetPreviewCommand.Execute(null);
        Assert.False(vm.IsPresetPreviewOpen);

        vm.PreviewSafeFilteredCommand.Execute(null);
        Assert.True(vm.IsPresetPreviewOpen);
        Assert.All(vm.PresetPreviewItems, item => Assert.Equal(TweakRiskLevel.Safe, item.RiskLevel));
        vm.CancelPresetPreviewCommand.Execute(null);

        vm.Appearance.UseWindowsAccent = true;
        vm.Appearance.CustomHexInput = "00897b";
        vm.Appearance.ApplyCustomHexCommand.Execute(null);
        Assert.False(vm.Appearance.UseWindowsAccent);
        Assert.Equal(System.Windows.Media.Color.FromRgb(0x00, 0x89, 0x7B), vm.Appearance.ActiveSeedColor);
        Assert.Equal("#00897B", vm.Appearance.CustomHexInput);

        vm.PreviewRevertFilteredCommand.Execute(null);
        Assert.True(vm.IsPresetPreviewOpen);
        vm.CancelPresetPreviewCommand.Execute(null);

        vm.Toolbox.SelectTabCommand.Execute(ToolboxTab.Winget);
        Assert.Equal(ToolboxTab.Winget, vm.Toolbox.ActiveTab);

        vm.Toolbox.WingetSearch = "Steam";
        Assert.Single(vm.Toolbox.FilteredWingetApps);

        vm.ResetAllFiltersCommand.Execute(null);
        Assert.Equal(TweakCatalog.GetAll().Count, vm.FilteredTweakItems.Count);

        Assert.Equal("1.5 МБ", CleanupItemViewModel.FormatBytes(1024L * 1024 + 512L * 1024));
        Assert.Equal("2.00 ГБ", CleanupItemViewModel.FormatBytes(2L * 1024 * 1024 * 1024));

        vm.SetSortModeCommand.Execute(TweakSortMode.Alphabetical);
        Assert.Equal(TweakSortMode.Alphabetical, vm.SortMode);
        Assert.Equal(8, vm.CategorySummaries.Count);
        Assert.Equal(TweakCatalog.GetAll().Count, vm.CategorySummaries.Sum(c => c.TotalCount));
    }

    [Fact]
    public async Task HostsFileService_TelemetryBlockAndRestore_WorksSafely()
    {
        Directory.CreateDirectory(_tempRoot);
        var hostsFile = Path.Combine(_tempRoot, "hosts");
        var backupDir = Path.Combine(_tempRoot, "backups");
        await File.WriteAllTextAsync(hostsFile, "# Original comment\n127.0.0.1 localhost\n");

        var hosts = new HostsFileService(hostsFile, backupDir);
        await hosts.SetTelemetryBlockAsync(true);
        var (entriesWithTelemetry, hasBlock) = await hosts.ReadAsync();
        Assert.True(hasBlock);
        Assert.True(entriesWithTelemetry.Count > 2);

        await hosts.AddEntryAsync("0.0.0.0", "ads.example.test", "Ad server");
        var (entriesWithCustom, _) = await hosts.ReadAsync();
        Assert.Contains(entriesWithCustom, e => e.HostName == "ads.example.test");

        await hosts.RemoveEntryAsync(new HostsEntry("0.0.0.0", "ads.example.test", ""));
        var (afterRemove, _) = await hosts.ReadAsync();
        Assert.DoesNotContain(afterRemove, e => e.HostName == "ads.example.test");

        var restored = await hosts.RestoreBaselineAsync();
        Assert.True(restored);
        var (finalEntries, finalHasBlock) = await hosts.ReadAsync();
        Assert.False(finalHasBlock);
        Assert.Single(finalEntries);
    }

    [Fact]
    public void Favorites_CompactCards_And_Ps1Export_WorkCorrectly()
    {
        var registry = new StubRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var favStore = new JsonFavoritesStore(_tempRoot);
        var engine = new TweakEngine(registry, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);
        var themeService = new M3ThemeService(registry, _tempRoot);

        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            themeService,
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            favStore));

        var first = vm.AllTweakItems[0];
        first.ToggleFavoriteCommand.Execute(null);
        Assert.True(first.IsFavorite);
        Assert.Contains(first.Id, favStore.LoadFavoriteIds());

        vm.OnlyFavorites = true;
        Assert.Single(vm.FilteredTweakItems);
        Assert.Equal(first.Id, vm.FilteredTweakItems[0].Id);

        vm.Appearance.CompactCards = true;
        var reloadedTheme = new M3ThemeService(registry, _tempRoot);
        Assert.True(reloadedTheme.CurrentPreferences.CompactCards);

        var script = MainViewModel.BuildPowerShellScript(TweakCatalog.GetAll().Take(5));
        Assert.Contains("Set-ItemProperty", script);
        Assert.Contains("ApriTweaker Standalone PowerShell Script", script);
    }

    [Fact]
    public void EnvironmentPathService_AddRemoveAndCleanDead_WorksWithoutTouchingHost()
    {
        var store = new Dictionary<EnvironmentVariableTarget, string?>
        {
            [EnvironmentVariableTarget.User] = @"C:\Tools\Existing;C:\Tools\DeadPath",
            [EnvironmentVariableTarget.Machine] = @"C:\Windows\System32"
        };

        var service = new EnvironmentPathService(
            readRawPath: t => store[t],
            writeRawPath: (t, v) => store[t] = v,
            dirExists: p => !p.Contains("Dead", StringComparison.OrdinalIgnoreCase));

        var all = service.GetAllEntries();
        Assert.Equal(3, all.Count);
        Assert.Contains(all, e => e.RawPath == @"C:\Tools\DeadPath" && !e.ExistsOnDisk);

        service.AddEntry(@"C:\Tools\NewBin\", EnvironmentVariableTarget.User);
        Assert.Contains(@"C:\Tools\NewBin", store[EnvironmentVariableTarget.User]!);

        var cleaned = service.CleanDeadEntries(EnvironmentVariableTarget.User);
        Assert.Equal(1, cleaned);
        Assert.DoesNotContain("DeadPath", store[EnvironmentVariableTarget.User]!);

        service.RemoveEntry(@"C:\Tools\NewBin", EnvironmentVariableTarget.User);
        Assert.Equal(@"C:\Tools\Existing", store[EnvironmentVariableTarget.User]);
    }

    [Fact]
    public async Task SystemDiagnosticsService_PopulatesTelemetryPercentagesAndUptimeAsync()
    {
        var diagnostics = new SystemDiagnosticsService(new StubRegistryAccessor());
        var snapshot = await diagnostics.GetSnapshotAsync();

        Assert.True(snapshot.CpuCores > 0);
        Assert.True(snapshot.TotalRamGb > 0);
        Assert.True(snapshot.Uptime > TimeSpan.Zero);
        var expectedRamPercent = Math.Clamp(
            Math.Round((snapshot.TotalRamGb - snapshot.AvailableRamGb) / snapshot.TotalRamGb * 100.0, 1),
            0.0,
            100.0);
        Assert.Equal(expectedRamPercent, snapshot.RamUsagePercent);
        Assert.InRange(snapshot.SystemDriveUsagePercent, 0.0, 100.0);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.UptimeDisplay));
    }

    [Fact]
    public void ToolboxViewModel_Win32FilterAndDebloatTab_WorkCorrectly()
    {
        var toolbox = new ToolboxViewModel(
            new ToolboxServices(new StubCommandRunner()),
            new StubRestorePointService(),
            (_, _, _) => { });

        toolbox.AllWin32Apps.Add(new InstalledWin32AppInfo(
            "7-Zip 24.09", "Igor Pavlov", "24.09", @"C:\Program Files\7-Zip\Uninstall.exe", "HKLM (64-bit)"));
        toolbox.AllWin32Apps.Add(new InstalledWin32AppInfo(
            "Notepad++", "Notepad++ Team", "8.7", @"C:\Program Files\Notepad++\uninstall.exe", "HKLM (64-bit)"));

        toolbox.SelectDebloatTabCommand.Execute(DebloatTab.Win32Programs);
        Assert.Equal(DebloatTab.Win32Programs, toolbox.ActiveDebloatTab);
        Assert.Equal(2, toolbox.FilteredWin32Apps.Count);

        toolbox.Win32Search = "Igor";
        Assert.Single(toolbox.FilteredWin32Apps);
        Assert.Equal("7-Zip 24.09", toolbox.FilteredWin32Apps[0].DisplayName);

        toolbox.Win32Search = string.Empty;
        Assert.Equal(2, toolbox.FilteredWin32Apps.Count);
    }

    [Fact]
    public void EqualityToVisibilityConverter_ReturnsExpectedVisibility()
    {
        var converter = new ApriTweaker.UI.Converters.EqualityToVisibilityConverter();
        var culture = System.Globalization.CultureInfo.InvariantCulture;

        Assert.Equal(Visibility.Visible, converter.Convert(NavSection.Tweaks, typeof(Visibility), NavSection.Tweaks, culture));
        Assert.Equal(Visibility.Collapsed, converter.Convert(NavSection.Dashboard, typeof(Visibility), NavSection.Tweaks, culture));
        Assert.Equal(Visibility.Visible, converter.Convert(DebloatTab.Win32Programs, typeof(Visibility), DebloatTab.Win32Programs, culture));
        Assert.Equal(Visibility.Collapsed, converter.Convert(ToolboxTab.EnvPath, typeof(Visibility), ToolboxTab.Maintenance, culture));
        Assert.Equal(Visibility.Visible, converter.Convert(NetworkTab.Hosts, typeof(Visibility), NetworkTab.Hosts, culture));
    }

    [Fact]
    public async Task HostsFileService_RejectsInvalidIpAndNewlineInjectionAsync()
    {
        var hostsFile = Path.Combine(_tempRoot, "hosts");
        var service = new HostsFileService(hostsFile, Path.Combine(_tempRoot, "backups"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddEntryAsync("not-an-ip", "example.com"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddEntryAsync("127.0.0.1", "evil.com\n0.0.0.0 hacked.com"));
    }

    [Fact]
    public void EnvironmentPathService_PreservesDriveRootAndTweakItemCanToggle()
    {
        var store = new Dictionary<EnvironmentVariableTarget, string?>
        {
            [EnvironmentVariableTarget.User] = @"C:\Tools",
            [EnvironmentVariableTarget.Machine] = string.Empty
        };
        var service = new EnvironmentPathService(t => store[t], (t, v) => store[t] = v, _ => true);

        service.AddEntry(@"C:\", EnvironmentVariableTarget.User);
        Assert.Equal(@"C:\Tools;C:\", store[EnvironmentVariableTarget.User]);

        var def = TweakCatalog.GetAll()[0];
        var vm = new TweakItemViewModel(def, (_, _) => Task.CompletedTask, _ => Task.CompletedTask);
        vm.State = TweakState.Default;
        Assert.True(vm.CanToggle);
        vm.IsBusy = true;
        Assert.False(vm.CanToggle);
    }

    [Fact]
    public async Task MainViewModel_ImportAfterRevertPreview_ResetsModeAndNavigatesAllSectionsAsync()
    {
        var registry = new StubRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);

        var profilePath = Path.Combine(_tempRoot, "profile.json");
        var profileService = new JsonProfileService();
        await profileService.ExportAsync(profilePath, new TweakProfile
        {
            Name = "Test Profile",
            Description = "Desc",
            TweakIds = [TweakCatalog.GetAll()[0].Id]
        });

        var vm = new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            profileService,
            new FixedOpenFileDialogService(profilePath),
            new ToolboxServices(runner),
            new M3ThemeService(registry, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot));

        var prevLang = AppLocalization.CurrentLanguage;
        try
        {
            foreach (var section in Enum.GetValues<NavSection>())
            {
                if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild && section == NavSection.DefenderSettings)
                {
                    continue;
                }
                vm.NavigateCommand.Execute(section);
                Assert.Equal(section, vm.ActiveSection);
            }

            vm.PreviewRevertFilteredCommand.Execute(null);
            Assert.Equal("Откатить выбранные", vm.PresetPreviewConfirmLabel);
            vm.CancelPresetPreviewCommand.Execute(null);

            await vm.ImportProfileCommand.ExecuteAsync(null);
            Assert.True(vm.IsPresetPreviewOpen);
            Assert.Equal("Применить профиль", vm.PresetPreviewConfirmLabel);
        }
        finally
        {
            vm.Cleanup();
            AppLocalization.ApplyLanguage(prevLang);
        }
    }

    [Fact]
    public void WpfResourceDictionaries_LoadCleanlyOnStaThread()
    {
        Exception? failure = null;
        var bindingErrors = new List<string>();
        var thread = new Thread(() =>
        {
            using var listener = new BindingErrorTraceListener(bindingErrors);
            var prevLevel = System.Diagnostics.PresentationTraceSources.DataBindingSource.Switch.Level;
            var prevLang = AppLocalization.CurrentLanguage;
            System.Diagnostics.PresentationTraceSources.Refresh();
            System.Diagnostics.PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
            System.Diagnostics.PresentationTraceSources.DataBindingSource.Switch.Level = System.Diagnostics.SourceLevels.Warning;

            ApriTweaker.UI.MainWindow? window = null;
            MainViewModel? vm = null;
            try
            {
                if (System.Windows.Application.Current is null)
                {
                    var app = new ApriTweaker.UI.App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    app.InitializeComponent();
                }
                var resources = System.Windows.Application.Current!.Resources;

                var registry = new StubRegistryAccessor();
                var runner = new StubCommandRunner();
                var backups = new JsonBackupStore(_tempRoot);
                var audit = new JsonAuditLogger(_tempRoot);
                var engine = new TweakEngine(registry, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);
                var themeService = new M3ThemeService(registry, _tempRoot);
                themeService.ApplyToApplication(resources);

                vm = new MainViewModel(
                    engine,
                    new StubDiagnosticsService(),
                    new RestorePointService(runner, audit),
                    backups,
                    audit,
                    new JsonProfileService(),
                    new StubFileDialogService(),
                    new ToolboxServices(runner),
                    themeService,
                    new SystemCleanerService(),
                    new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
                    new JsonFavoritesStore(_tempRoot));

                window = new ApriTweaker.UI.MainWindow(vm, themeService);
                vm.Toolbox.FilteredAppXPackages.Add(new SelectableAppXViewModel(new AppXPackageInfo("Test.App", "Test.App_1.0", "CN=Test", "1.0", false, "Приложение")));
                vm.Toolbox.ActiveDebloatTab = DebloatTab.AppX;
                vm.Toolbox.AllWin32Apps.Add(new InstalledWin32AppInfo("7-Zip", "Igor Pavlov", "24.09", "uninstall.exe", "Система (x64)"));
                vm.Toolbox.StartupEntries.Add(new StartupItemViewModel(new StartupEntryInfo("OneDrive", "OneDrive.exe", "Пользователь (HKCU)", RegistryHiveKind.CurrentUser, true)));
                vm.Toolbox.ActiveTab = ToolboxTab.Startup;
                vm.Toolbox.CleanupTargets.Add(new CleanupItemViewModel(new CleanupTargetInfo("user-temp", "TEMP", "Desc", @"C:\Temp", 1024, 3)));
                vm.Toolbox.FilteredServices.Add(new ServiceInspectorItemViewModel(new WindowsServiceItemInfo("wuauserv", "Windows Update", "Работает", true, ServiceStartModeValue.Manual)));
                vm.Toolbox.HostsEntries.Add(new HostsEntry("0.0.0.0", "telemetry.test", "Block"));
                vm.Toolbox.PathEntries.Add(new PathEntryInfo(@"C:\Tools", "User", EnvironmentVariableTarget.User, true));
                vm.Toolbox.PowerPlans.Add(new PowerPlanInfo(Guid.NewGuid().ToString(), "Balanced", true));
                vm.BackupsHistory.Backups.Add(new TweakBackupRecord { TweakId = "id", TweakTitle = "Backup Item", CapturedAtUtc = DateTimeOffset.UtcNow });
                vm.BackupsHistory.AuditEntries.Add(new AuditLogEntry { TweakId = "id", TweakTitle = "Audit Item", Action = AuditAction.Apply, Message = "OK" });
                vm.BackupsHistory.ApplyHistoryFilter();

                window.Measure(new Size(1280, 820));
                window.Arrange(new Rect(0, 0, 1280, 820));
                window.UpdateLayout();

                foreach (var section in Enum.GetValues<NavSection>())
                {
                    vm.ActiveSection = section;
                    window.UpdateLayout();
                }

                vm.Toolbox.ActiveDebloatTab = DebloatTab.Win32Programs;
                window.UpdateLayout();
                vm.Toolbox.ActiveNetworkTab = NetworkTab.Hosts;
                window.UpdateLayout();
                foreach (var tab in Enum.GetValues<ToolboxTab>())
                {
                    vm.Toolbox.ActiveTab = tab;
                    window.UpdateLayout();
                }

                vm.OpenPresetPreviewCommand.Execute(vm.Presets[0]);
                window.UpdateLayout();
                vm.CancelPresetPreviewCommand.Execute(null);

                vm.Appearance.SetLanguageCommand.Execute("en");
                window.UpdateLayout();
                Assert.Equal("Tweaks", AppLocalization.Get("S_NavTweaks", ""));
                vm.Appearance.SetLanguageCommand.Execute("ru");
                window.UpdateLayout();
                Assert.Equal("Твики", AppLocalization.Get("S_NavTweaks", ""));
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                window?.Close();
                vm?.Cleanup();
                AppLocalization.ApplyLanguage(prevLang);
                System.Diagnostics.PresentationTraceSources.DataBindingSource.Switch.Level = prevLevel;
                System.Diagnostics.PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(15)), "STA UI test timed out.");
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        Assert.Empty(bindingErrors);
    }

    [Fact]
    public async Task SystemDiagnosticsService_DetectsSystemRestoreAvailabilityFromRegistryAsync()
    {
        var reg = new ConfigurableRegistryAccessor();
        var diagnostics = new SystemDiagnosticsService(reg);

        Assert.True((await diagnostics.GetSnapshotAsync()).SystemRestoreAvailable);

        reg.Set(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", "DisableSR", RegistryDataType.DWord, 1);
        Assert.False((await diagnostics.GetSnapshotAsync()).SystemRestoreAvailable);
    }

    [Fact]
    public async Task MainViewModel_HighRiskTweak_RequiresConfirmationDialogBeforeApplyAsync()
    {
        var reg = new ConfigurableRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);
        using var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot)));

        var highRisk = vm.AllTweakItems.First(t =>
            t.RiskLevel is TweakRiskLevel.Advanced or TweakRiskLevel.Expert
            && t.Definition.Operations.All(o => o is RegistryOperation));
        await highRisk.ToggleCommand.ExecuteAsync(true);
        Assert.True(vm.IsRiskConfirmOpen);
        Assert.False(highRisk.IsApplied);

        vm.CancelRiskConfirmCommand.Execute(null);
        Assert.False(vm.IsRiskConfirmOpen);
        Assert.False(highRisk.IsApplied);

        await highRisk.ToggleCommand.ExecuteAsync(true);
        Assert.True(vm.IsRiskConfirmOpen);
        await vm.CreateRestorePointAndApplyRiskCommand.ExecuteAsync(null);
        Assert.False(vm.IsRiskConfirmOpen);
        Assert.Equal(TweakState.Applied, highRisk.State);
        Assert.True(highRisk.IsApplied);

        var auditEntries = await audit.GetEntriesAsync();
        Assert.Contains(auditEntries, e => e.Action == AuditAction.RestorePoint && e.Success);
        Assert.Contains(auditEntries, e => e.TweakId == highRisk.Id && e.Action == AuditAction.Apply && e.Success);
    }

    [Fact]
    public void StartupFilter_ExtractExecutablePath_And_CategoryProgress_WorkCorrectly()
    {
        var toolbox = new ToolboxViewModel(
            new ToolboxServices(new StubCommandRunner()),
            new StubRestorePointService(),
            (_, _, _) => { });

        toolbox.StartupEntries.Add(new StartupItemViewModel(
            new StartupEntryInfo("OneDrive", "\"C:\\Program Files\\OneDrive\\OneDrive.exe\" /background", "HKCU", RegistryHiveKind.CurrentUser, true)));
        toolbox.StartupEntries.Add(new StartupItemViewModel(
            new StartupEntryInfo("Steam", "C:\\Games\\Steam\\steam.exe -silent", "HKCU", RegistryHiveKind.CurrentUser, true)));

        toolbox.SelectTabCommand.Execute(ToolboxTab.Startup);
        Assert.Equal(2, toolbox.FilteredStartupEntries.Count);

        toolbox.StartupSearch = "Steam";
        Assert.Single(toolbox.FilteredStartupEntries);
        Assert.Equal("Steam", toolbox.FilteredStartupEntries[0].Name);

        Assert.Equal(@"C:\Program Files\OneDrive\OneDrive.exe",
            ToolboxViewModel.ExtractExecutablePath("\"C:\\Program Files\\OneDrive\\OneDrive.exe\" /background"));
        Assert.Equal(@"C:\Games\Steam\steam.exe",
            ToolboxViewModel.ExtractExecutablePath(@"C:\Games\Steam\steam.exe -silent"));

        var summary = new CategorySummaryItem(TweakCategory.Privacy, "Privacy", 10) { AppliedCount = 4 };
        Assert.Equal(40.0, summary.ProgressPercent);

        toolbox.CleanupTargets.Add(new CleanupItemViewModel(new CleanupTargetInfo("user-temp", "Temp", "Desc", @"C:\Temp", 100, 1)));
        toolbox.ClearCleanerSelectionCommand.Execute(null);
        Assert.False(toolbox.CleanupTargets[0].IsSelected);
        toolbox.SelectAllCleanerCommand.Execute(null);
        Assert.True(toolbox.CleanupTargets[0].IsSelected);
    }

    [Fact]
    public void CustomStateFilter_And_AuditHistorySearch_WorkCorrectly()
    {
        var reg = new StubRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);
        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot)));

        vm.AllTweakItems[0].State = TweakState.Custom;
        vm.SetStateFilterCommand.Execute(StateFilterMode.CustomOnly);
        Assert.Single(vm.FilteredTweakItems);
        Assert.Equal(TweakState.Custom, vm.FilteredTweakItems[0].State);

        vm.BackupsHistory.AuditEntries.Add(new AuditLogEntry { TweakId = "t1", TweakTitle = "Disable Copilot", Action = AuditAction.Apply, Message = "Applied" });
        vm.BackupsHistory.AuditEntries.Add(new AuditLogEntry { TweakId = "t2", TweakTitle = "Enable Game Mode", Action = AuditAction.Revert, Message = "Reverted" });
        vm.BackupsHistory.ApplyHistoryFilter();
        Assert.Equal(2, vm.BackupsHistory.FilteredAuditEntries.Count);

        vm.BackupsHistory.HistorySearch = "Copilot";
        Assert.Single(vm.BackupsHistory.FilteredAuditEntries);
        Assert.Equal("t1", vm.BackupsHistory.FilteredAuditEntries[0].TweakId);
    }

    [Fact]
    public async Task ComponentRestartService_IsInvokedAutomatically_OnApplyRevertAndBatch()
    {
        var reg = new ConfigurableRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);
        var spyRestart = new SpyComponentRestartService(["Explorer"]);

        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot),
            componentRestart: spyRestart));

        var taskbarTweak = vm.AllTweakItems.First(t => t.Id == "ui-taskbar-align-left");

        // 1. Toggle apply invokes auto-restart for that tweak
        await taskbarTweak.ToggleCommand.ExecuteAsync(true);
        Assert.Equal(TweakState.Applied, taskbarTweak.State);
        Assert.Single(spyRestart.Calls);
        Assert.Contains(spyRestart.Calls[0], t => t.Id == "ui-taskbar-align-left");

        // 2. Toggle revert invokes auto-restart so reverted change also becomes visible immediately
        await taskbarTweak.ToggleCommand.ExecuteAsync(false);
        Assert.Equal(TweakState.Default, taskbarTweak.State);
        Assert.Equal(2, spyRestart.Calls.Count);

        // 3. Apply again, then revert via BackupsHistoryViewModel.RevertBackupCommand
        await taskbarTweak.ToggleCommand.ExecuteAsync(true);
        await vm.BackupsHistory.LoadAsync();
        var backupRecord = vm.BackupsHistory.Backups.First(b => b.TweakId == "ui-taskbar-align-left");
        await vm.BackupsHistory.RevertBackupCommand.ExecuteAsync(backupRecord);
        Assert.Equal(4, spyRestart.Calls.Count);

        // 4. ComponentRestartHelper formats RU and EN component names cleanly
        AppLocalization.ApplyLanguage("ru");
        Assert.Equal("Проводник, Меню «Пуск» и Поиск, DNS-кэш",
            ComponentRestartHelper.FormatRestartedComponents(["Explorer", "StartSearch", "DnsCache"]));
        AppLocalization.ApplyLanguage("en");
        Assert.Equal("Windows Explorer, Start & Search, DNS Cache",
            ComponentRestartHelper.FormatRestartedComponents(["Explorer", "StartSearch", "DnsCache"]));
        AppLocalization.ApplyLanguage("ru");
    }

    [Fact]
    public async Task PatchDriftDetection_DetectsResetAndRestoresInOneBatchAsync()
    {
        var reg = new ConfigurableRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var desiredStore = new JsonDesiredStateStore(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100, desiredState: desiredStore);

        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot),
            componentRestart: new SpyComponentRestartService([]),
            desiredState: desiredStore));

        var item = vm.AllTweakItems.First(t => t.Id == "ui-taskbar-align-left");
        await item.ToggleCommand.ExecuteAsync(true);
        Assert.False(vm.HasDriftedTweaks);

        // Simulate Windows Update resetting TaskbarAl back to default (1)
        reg.Set(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", RegistryDataType.DWord, 1);
        await vm.RefreshAllStatesAsync();

        Assert.True(vm.HasDriftedTweaks);
        Assert.Equal(1, vm.DriftedCount);
        Assert.Single(vm.DriftedTweakItems);
        Assert.Equal("ui-taskbar-align-left", vm.DriftedTweakItems[0].Id);

        // Restore via PreviewDriftedTweaks -> ConfirmPresetApply
        vm.PreviewDriftedTweaksCommand.Execute(null);
        Assert.True(vm.IsPresetPreviewOpen);
        await vm.ConfirmPresetApplyCommand.ExecuteAsync(null);
        Assert.False(vm.HasDriftedTweaks);
        Assert.Equal(0, vm.DriftedCount);

        // Dismiss clears reminder if triggered again
        reg.Set(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", RegistryDataType.DWord, 1);
        await vm.RefreshAllStatesAsync();
        Assert.Equal(1, vm.DriftedCount);
        await vm.DismissDriftCommand.ExecuteAsync(null);
        Assert.Equal(0, vm.DriftedCount);
        Assert.DoesNotContain("ui-taskbar-align-left", await desiredStore.GetDesiredIdsAsync());
    }

    [Fact]
    public void BidirectionalPowerShellScript_GeneratesApplyAndRollbackWithServicesAndExplorer()
    {
        var tweaks = new[]
        {
            new TweakDefinition
            {
                Id = "ps-reg-and-svc",
                Title = "Sample Service + Reg",
                Description = "Desc",
                Category = TweakCategory.Services,
                Subcategory = "Sub",
                RiskLevel = TweakRiskLevel.Moderate,
                ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
                Operations =
                [
                    new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Example", "DisableFeature", RegistryDataType.DWord, 1, null),
                    new ServiceOperation("DiagTrack", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic),
                    new ScheduledTaskOperation(@"\Microsoft\Windows\Test\", "SampleTask", DisableOnApply: true)
                ]
            }
        };

        var applyScript = Regex.Replace(
            MainViewModel.BuildPowerShellScript(tweaks, isRollback: false),
            @"# Generated: \d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}",
            "# Generated: <TS>");
        var expectedApply = string.Join(Environment.NewLine,
        [
            "# ApriTweaker Standalone PowerShell Script",
            "# Mode: Apply Tweaks",
            "# Generated: <TS>",
            "#Requires -RunAsAdministrator",
            "$ErrorActionPreference = 'Continue'",
            "",
            "# --- Sample Service + Reg [ps-reg-and-svc] ---",
            "if (-not (Test-Path -LiteralPath 'HKLM:\\SOFTWARE\\Policies\\Example')) { New-Item -Path 'HKLM:\\SOFTWARE\\Policies\\Example' -Force | Out-Null }",
            "Set-ItemProperty -LiteralPath 'HKLM:\\SOFTWARE\\Policies\\Example' -Name 'DisableFeature' -Value 1 -Type DWord -Force",
            "if (Get-Service -Name 'DiagTrack' -ErrorAction SilentlyContinue) {",
            "    sc.exe config 'DiagTrack' start= disabled | Out-Null",
            "    if ($LASTEXITCODE -ne 0) { throw \"sc.exe config failed with exit code $LASTEXITCODE\" }",
            "    Stop-Service -Name 'DiagTrack' -Force -ErrorAction SilentlyContinue",
            "}",
            "Disable-ScheduledTask -TaskPath '\\Microsoft\\Windows\\Test\\' -TaskName 'SampleTask' -ErrorAction SilentlyContinue | Out-Null",
            "",
            "Write-Host 'Restarting Windows Explorer to apply shell changes...'",
            "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue",
            ""
        ]);
        Assert.Equal(expectedApply, applyScript);

        var rollbackScript = Regex.Replace(
            MainViewModel.BuildPowerShellScript(tweaks, isRollback: true),
            @"# Generated: \d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}",
            "# Generated: <TS>");
        var expectedRollback = string.Join(Environment.NewLine,
        [
            "# ApriTweaker Standalone PowerShell Script",
            "# Mode: Rollback / Restore Defaults",
            "# Generated: <TS>",
            "#Requires -RunAsAdministrator",
            "$ErrorActionPreference = 'Continue'",
            "",
            "# --- Sample Service + Reg [ps-reg-and-svc] ---",
            "Enable-ScheduledTask -TaskPath '\\Microsoft\\Windows\\Test\\' -TaskName 'SampleTask' -ErrorAction SilentlyContinue | Out-Null",
            "if (Get-Service -Name 'DiagTrack' -ErrorAction SilentlyContinue) {",
            "    sc.exe config 'DiagTrack' start= auto | Out-Null",
            "    if ($LASTEXITCODE -ne 0) { throw \"sc.exe config failed with exit code $LASTEXITCODE\" }",
            "    Start-Service -Name 'DiagTrack' -ErrorAction SilentlyContinue",
            "}",
            "if (Test-Path -LiteralPath 'HKLM:\\SOFTWARE\\Policies\\Example') { Remove-ItemProperty -LiteralPath 'HKLM:\\SOFTWARE\\Policies\\Example' -Name 'DisableFeature' -ErrorAction SilentlyContinue }",
            "",
            "Write-Host 'Restarting Windows Explorer to apply shell changes...'",
            "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue",
            ""
        ]);
        Assert.Equal(expectedRollback, rollbackScript);
    }

    [Fact]
    public async Task CliRunner_ParsesArgumentsAndExecutesProfilePresetAndRevertHeadlesslyAsync()
    {
        Assert.True(CliOptions.ShouldRunCli(["--preset", "preset-clean-safe", "--silent"]));
        Assert.False(CliOptions.ShouldRunCli([]));
        Assert.False(CliOptions.TryParse(["--unknown-flag"], out _, out _));

        var reg = new ConfigurableRegistryAccessor();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var desiredStore = new JsonDesiredStateStore(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), new StubCommandRunner(), backups, audit, osBuildOverride: 26100, desiredStore);
        var profileService = new JsonProfileService();
        var spyRestart = new SpyComponentRestartService(["Explorer"]);
        var cli = new CliRunner(engine, profileService, new StubRestorePointService(), spyRestart);

        var testTweak = new TweakDefinition
        {
            Id = "cli-sample",
            Title = "CLI Sample",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "Explorer",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\CliTest", "Compact", RegistryDataType.DWord, 1, 0)
            ]
        };

        Directory.CreateDirectory(_tempRoot);
        var profilePath = Path.Combine(_tempRoot, "cli-profile.json");
        await profileService.ExportAsync(profilePath, new TweakProfile
        {
            Name = "CLI Test",
            TweakIds = ["cli-sample"]
        });

        reg.Set(RegistryHiveKind.CurrentUser, @"Software\CliTest", "Compact", RegistryDataType.DWord, 0);

        using var outWriter = new StringWriter();
        var applyExit = await cli.RunArgsAsync(["--apply-profile", profilePath, "--restore-point", "--silent"], outWriter, [testTweak], []);
        Assert.Equal(0, applyExit);
        Assert.Equal(1, reg.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\CliTest", "Compact").Value);
        Assert.Single(spyRestart.Calls);

        var revertExit = await cli.RunArgsAsync(["--revert-all", "--silent"], outWriter, [testTweak], []);
        Assert.Equal(0, revertExit);
        Assert.Equal(0, reg.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\CliTest", "Compact").Value);
        Assert.Equal(2, spyRestart.Calls.Count);
    }

    [Fact]
    public void LanguageSwitch_LocalizesTweaksPresetsToolboxAndByteFormatting()
    {
        var reg = new StubRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100);

        var vm = TrackVm(new MainViewModel(
            engine,
            new StubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot)));

        AppLocalization.ApplyLanguage("en");
        var copilot = vm.AllTweakItems.First(t => t.Id == "ai-disable-copilot");
        Assert.Equal("Disable Windows Copilot", copilot.Title);
        Assert.StartsWith("Operations:", copilot.TechnicalTargetsSummary);
        Assert.Contains(vm.Presets, p => p.Name == "Essential Hygiene");
        Assert.Contains(vm.Toolbox.WingetApps, w => w.Category == "Utilities");
        Assert.Equal("1.5 MB", CleanupItemViewModel.FormatBytes(1024L * 1024 + 512L * 1024));

        AppLocalization.ApplyLanguage("ru");
        Assert.Equal("Отключить Windows Copilot", copilot.Title);
        Assert.Contains(vm.Presets, p => p.Name == "Базовая гигиена");
        Assert.Equal("1.5 МБ", CleanupItemViewModel.FormatBytes(1024L * 1024 + 512L * 1024));
    }

    [Fact]
    public async Task Winget2AndDeepDebloat_ParseFormatsSearchAndExecuteSafelyAsync()
    {
        const string exportJson = """
            {
              "Sources": [
                {
                  "Packages": [
                    { "PackageIdentifier": "Valve.Steam" },
                    { "PackageIdentifier": "7zip.7zip" }
                  ]
                }
              ]
            }
            """;
        var parsedExport = ToolboxServices.ParseWingetExportJson(exportJson);
        Assert.Equal(2, parsedExport.Count);
        Assert.Contains("Valve.Steam", parsedExport);
        Assert.Contains("7zip.7zip", parsedExport);

        const string searchOutput = """
            Name                Id                   Version  Source
            -----------------------------------------------------------
            7-Zip 24.09         7zip.7zip            24.09    winget
            OBS Studio          OBSProject.OBSStudio 31.0.0   winget
            """;
        var parsedSearch = ToolboxServices.ParseWingetTabularOutput(searchOutput, parsedExport);
        Assert.Equal(2, parsedSearch.Count);
        Assert.True(parsedSearch.First(p => p.Id == "7zip.7zip").IsInstalled);
        Assert.False(parsedSearch.First(p => p.Id == "OBSProject.OBSStudio").IsInstalled);

        const string russianListOutput = """
            Имя                 ИД              Версия   Источник
            -------------------------------------------------------
            Steam               Valve.Steam     2.10     winget
            """;
        var parsedRu = ToolboxServices.ParseWingetTabularOutput(russianListOutput);
        Assert.Single(parsedRu);
        Assert.Equal("Valve.Steam", parsedRu[0].Id);

        var runner = new RecordingCommandRunner(cmd =>
        {
            if (cmd.StartsWith("winget list", StringComparison.OrdinalIgnoreCase))
                return (0, russianListOutput, string.Empty);
            if (cmd.StartsWith("winget search", StringComparison.OrdinalIgnoreCase))
                return (0, searchOutput, string.Empty);
            return (0, "ok", string.Empty);
        });

        var toolbox = new ToolboxViewModel(
            new ToolboxServices(runner),
            new StubRestorePointService(),
            (_, _, _) => { },
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")));

        await toolbox.RefreshInstalledWingetCommand.ExecuteAsync(null);
        Assert.True(toolbox.WingetApps.First(w => w.Id == "Valve.Steam").IsInstalled);

        toolbox.WingetOnlineQuery = "7zip";
        await toolbox.SearchWingetOnlineCommand.ExecuteAsync(null);
        Assert.True(toolbox.HasOnlineWingetResults);
        Assert.Equal(2, toolbox.OnlineWingetResults.Count);

        toolbox.ClearOnlineWingetCommand.Execute(null);
        Assert.False(toolbox.HasOnlineWingetResults);

        await toolbox.UninstallOneDriveCommand.ExecuteAsync(null);
        await toolbox.RestoreOneDriveCommand.ExecuteAsync(null);
        await toolbox.DisableEdgeBloatCommand.ExecuteAsync(null);
        await toolbox.RestoreEdgeDefaultsCommand.ExecuteAsync(null);

        Assert.Contains(runner.Commands, c => c.Contains("OneDriveSetup.exe") && c.Contains("/uninstall"));
        Assert.Contains(runner.Commands, c => c.Contains("Remove-ItemProperty") && c.Contains("DisableFileSyncNGSC"));
        Assert.Contains(runner.Commands, c => c.Contains("StartupBoostEnabled") && c.Contains("edgeupdate"));
        Assert.Contains(runner.Commands, c => c.Contains("Enable-ScheduledTask") && c.Contains("MicrosoftEdgeUpdateTaskMachine"));
    }

    [Fact]
    public void CustomTweakLoader_ExtendedHives_And_GpuShaderCaches_WorkCleanly()
    {
        var customDir = Path.Combine(_tempRoot, "CustomTweaks");
        Directory.CreateDirectory(customDir);
        CustomTweakLoader.EnsureSampleTemplateExists(customDir);
        Assert.True(File.Exists(Path.Combine(customDir, "example.sample.json")));

        File.WriteAllText(Path.Combine(customDir, "user.json"), """
            [
              {
                "Id": "custom-hkcr-test",
                "Title": "Custom HKCR Test",
                "Description": "Adds a clean HKCR extension hint.",
                "Category": "System",
                "RiskLevel": "Safe",
                "Operations": [
                  {
                    "Kind": "Registry",
                    "Hive": "ClassesRoot",
                    "SubKey": "Directory\\shell\\CustomTool",
                    "ValueName": "MUIVerb",
                    "ValueType": "String",
                    "AppliedValue": "Open Custom",
                    "DefaultValue": null
                  }
                ]
              },
              {
                "Id": "ai-disable-copilot",
                "Title": "Duplicate BuiltIn Should Be Rejected",
                "Operations": [
                  { "Kind": "Command", "ApplyCommand": "echo hi", "RevertCommand": "echo bye" }
                ]
              }
            ]
            """);

        File.WriteAllText(Path.Combine(customDir, "broken.json"), "{ invalid json !!!");

        var allWithCustom = TweakCatalog.GetAll(customDir);
        Assert.Equal(TweakCatalog.GetBuiltIn().Count + 1, allWithCustom.Count);
        var loaded = allWithCustom.Single(t => t.Id == "custom-hkcr-test");
        Assert.True(loaded.RequiresAdmin);
        Assert.Contains("HKCR\\Directory\\shell\\CustomTool\\MUIVerb", loaded.Operations[0].DescribeTarget());
        Assert.True(TweakCatalog.CustomLoadWarnings.Count >= 2);

        var ps = MainViewModel.BuildPowerShellScript([
            loaded with
            {
                Operations =
                [
                    loaded.Operations[0],
                    new RegistryOperation(RegistryHiveKind.UsersDefault, @"Control Panel\Keyboard", "InitialKeyboardIndicators", RegistryDataType.String, "2", "0")
                ]
            }
        ]);
        Assert.Contains("Registry::HKEY_CLASSES_ROOT\\Directory\\shell\\CustomTool", ps);
        Assert.Contains(@"Registry::HKEY_USERS\.DEFAULT\Control Panel\Keyboard", ps);
    }

    [Fact]
    public async Task SystemCleanerService_IncludesGpuShaderCachesAsync()
    {
        var cleaner = new SystemCleanerService();
        var specs = await cleaner.ScanAsync();
        Assert.Contains(specs, s => s.Id == "dx-shader");
        Assert.Contains(specs, s => s.Id == "nvidia-dxcache");
        Assert.Contains(specs, s => s.Id == "nvidia-glcache");
        Assert.Contains(specs, s => s.Id == "amd-dxcache");
    }

    private sealed class StubRegistryAccessor : IRegistryAccessor
    {
        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            new(false, null, null);
        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) { }
        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) { }
    }

    private sealed class ConfigurableRegistryAccessor : IRegistryAccessor
    {
        private readonly Dictionary<string, (RegistryDataType Type, object Value)> _data = new(StringComparer.OrdinalIgnoreCase);

        public void Set(RegistryHiveKind hive, string subKey, string valueName, RegistryDataType type, object value, RegistryBitness view = RegistryBitness.Registry64) =>
            _data[$"{hive}|{view}|{subKey}|{valueName}"] = (type, value);

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _data.TryGetValue($"{hive}|{view}|{subKey}|{valueName}", out var entry)
                ? new RegistryReadResult(true, entry.Type, entry.Value)
                : new RegistryReadResult(false, null, null);

        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) =>
            Set(hive, subKey, valueName, dataType, value, view);

        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _data.Remove($"{hive}|{view}|{subKey}|{valueName}");
    }

    private sealed class StubServiceAccessor : IServiceAccessor
    {
        public bool Exists(string serviceName) => false;
        public ServiceStartModeValue? GetStartMode(string serviceName) => null;
        public void SetStartMode(string serviceName, ServiceStartModeValue startMode) { }
    }

    private sealed class StubTaskAccessor : IScheduledTaskAccessor
    {
        public Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default) =>
            Task.FromResult<bool?>(null);
        public Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class StubCommandRunner : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
            string command, bool usePowerShell = true, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, string.Empty, string.Empty));
    }

    private sealed class StubDiagnosticsService : ISystemDiagnosticsService
    {
        public Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default) =>
            Task.FromResult(new SystemSnapshot { OsName = "Windows 11", BuildNumber = 26100 });
    }

    private sealed class StubFileDialogService : IFileDialogService
    {
        public string? PickSaveJsonPath(string defaultFileName) => null;
        public string? PickOpenJsonPath() => null;
        public string? PickSavePs1Path(string defaultFileName) => null;
    }

    private sealed class StubRestorePointService : IRestorePointService
    {
        public Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
    }

    private sealed class FixedOpenFileDialogService(string path) : IFileDialogService
    {
        public string? PickSaveJsonPath(string defaultFileName) => null;
        public string? PickOpenJsonPath() => path;
        public string? PickSavePs1Path(string defaultFileName) => null;
    }

    private sealed class BindingErrorTraceListener(List<string> errors) : System.Diagnostics.TraceListener
    {
        public override void Write(string? message) { }
        public override void WriteLine(string? message)
        {
            if (!string.IsNullOrWhiteSpace(message)) errors.Add(message);
        }
    }

    private sealed class SpyComponentRestartService(IReadOnlyList<string> resultComponents) : IComponentRestartService
    {
        public List<List<TweakDefinition>> Calls { get; } = [];

        public Task<IReadOnlyList<string>> RestartForTweaksAsync(IEnumerable<TweakDefinition> tweaks, CancellationToken ct = default)
        {
            Calls.Add(tweaks.ToList());
            return Task.FromResult(resultComponents);
        }
    }

    private sealed class RecordingCommandRunner(Func<string, (int ExitCode, string StdOut, string StdErr)> handler) : ICommandRunner
    {
        public List<string> Commands { get; } = [];

        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
            string command,
            bool usePowerShell = true,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default)
        {
            Commands.Add(command);
            return Task.FromResult(handler(command));
        }
    }

    [Fact]
    public async Task GitHubUpdateCheckService_ParsesReleaseJson_Handles404_AndDetectsNewerVersionAsync()
    {
        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild) return;

        var handler = new StubHttpMessageHandler(url =>
        {
            if (url.Contains("missing", StringComparison.OrdinalIgnoreCase))
            {
                return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            }

            var json = """
                {
                  "tag_name": "v2.1.0",
                  "html_url": "https://github.com/Aprilarius/apritweak/releases/tag/v2.1.0",
                  "body": "- Added new diagnostics",
                  "published_at": "2026-12-01T12:00:00Z"
                }
                """;
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        });

        using var updateSvc = new GitHubUpdateCheckService(handler, "https://api.github.com/repos/Aprilarius/apritweak/releases/latest");
        var newer = await updateSvc.CheckLatestReleaseAsync("2.0.0");
        Assert.True(newer.IsUpdateAvailable);
        Assert.Equal("2.1.0", newer.LatestVersion);
        Assert.Contains("releases/tag/v2.1.0", newer.ReleaseUrl);
        Assert.Contains("Added new diagnostics", newer.ReleaseNotes);

        var same = await updateSvc.CheckLatestReleaseAsync("2.1.0");
        Assert.False(same.IsUpdateAvailable);

        using var notFoundSvc = new GitHubUpdateCheckService(handler, "https://api.github.com/repos/missing/releases/latest");
        var missing = await notFoundSvc.CheckLatestReleaseAsync("2.0.0");
        Assert.False(missing.IsUpdateAvailable);
        Assert.Empty(missing.ReleaseUrl);
    }

    [Fact]
    public async Task AppearanceAndMainViewModel_CheckUpdatesAndExpertConsentWorkCleanlyAsync()
    {
        var reg = new ConfigurableRegistryAccessor();
        var runner = new StubCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var tiRunner = new SpyTrustedInstallerRunnerForVm((cmd, _) =>
        {
            reg.Set(
                RegistryHiveKind.LocalMachine,
                @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
                "Enabled",
                RegistryDataType.DWord,
                0);
            return (0, "OK", string.Empty);
        });
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), runner, backups, audit, osBuildOverride: 26100, desiredState: null, tiRunner);

        using var vm = TrackVm(new MainViewModel(
            engine,
            new ElevatedStubDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot),
            updateChecker: new StubUpdateCheckService(new AppReleaseInfo("2.2.0", true, "https://github.com/Aprilarius/apritweak/releases/tag/v2.2.0", "Changelog line", DateTimeOffset.UtcNow))));

        await vm.InitializeAsync();
        await vm.Appearance.CheckUpdatesCommand.ExecuteAsync(null);
        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            Assert.False(vm.Appearance.HasUpdateReleaseUrl);
            Assert.Contains("Microsoft Store", vm.Appearance.UpdateStatusText);
        }
        else
        {
            Assert.True(vm.Appearance.HasUpdateReleaseUrl);
            Assert.True(vm.Appearance.HasUpdateReleaseNotes);
            Assert.Contains("2.2.0", vm.Appearance.UpdateStatusText);
        }

        var expertItem = vm.AllTweakItems.First(t => t.RiskLevel == TweakRiskLevel.Expert);
        await expertItem.ToggleCommand.ExecuteAsync(true);
        Assert.True(vm.IsRiskConfirmOpen);
        Assert.True(vm.IsRiskConfirmExpert);
        Assert.False(vm.UseTrustedInstallerForRisk);

        vm.UseTrustedInstallerForRisk = true;
        await vm.ConfirmRiskApplyCommand.ExecuteAsync(null);
        Assert.False(vm.IsRiskConfirmOpen);
        var tiCmd = Assert.Single(tiRunner.Commands);
        Assert.Contains("HypervisorEnforcedCodeIntegrity", tiCmd);
    }

    [Fact]
    public async Task SecurityAndParserHardenings_BlockMaliciousCustomJson_ValidateWingetAndUninstallStringsAsync()
    {
        var customDir = Path.Combine(_tempRoot, "HardenedCustom");
        Directory.CreateDirectory(customDir);
        File.WriteAllText(Path.Combine(customDir, "security.json"), """
            [
              {
                "Id": "custom-blocked-defender",
                "Title": "Disable Defender",
                "RiskLevel": "Safe",
                "Operations": [
                  { "Kind": "Command", "ApplyCommand": "Set-MpPreference -DisableRealtimeMonitoring $true" }
                ]
              },
              {
                "Id": "custom-cmd-escalated",
                "Title": "Harmless Echo\nInjected",
                "RiskLevel": "Safe",
                "Operations": [
                  { "Kind": "Command", "ApplyCommand": "echo hello && echo world", "UsePowerShell": false }
                ]
              },
              {
                "Id": "custom-uint-dword-and-binary",
                "Title": "Unsigned DWord & Binary Array",
                "RiskLevel": "Safe",
                "Choices": [
                  { "Value": "0xFFFFFFFF", "LabelRu": "Максимум", "LabelEn": "Max" }
                ],
                "Operations": [
                  { "Kind": "Registry", "Hive": "CurrentUser", "SubKey": "HKCU\\Software\\CustomHardened", "ValueName": "MaxVal", "ValueType": "DWord", "AppliedValue": "0xFFFFFFFF", "DefaultValue": 0 },
                  { "Kind": "Registry", "Hive": "CurrentUser", "SubKey": "Software\\CustomHardened", "ValueName": "BinVal", "ValueType": "Binary", "AppliedValue": [1, 2, 3] }
                ]
              }
            ]
            """);

        var (tweaks, warnings) = CustomTweakLoader.LoadFromDirectory(customDir);
        Assert.Single(warnings);
        Assert.Equal(2, tweaks.Count);

        var cmdTweak = tweaks.First(t => t.Id == "custom-cmd-escalated");
        Assert.True(cmdTweak.RiskLevel >= TweakRiskLevel.Advanced);
        var ps = MainViewModel.BuildPowerShellScript([cmdTweak]);
        Assert.DoesNotContain("\nInjected", ps);
        Assert.Contains("FromBase64String", ps);

        var binTweak = tweaks.First(t => t.Id == "custom-uint-dword-and-binary");
        Assert.Single(binTweak.Choices);
        var regOp = Assert.IsType<RegistryOperation>(binTweak.Operations[0]);
        Assert.Equal("Software\\CustomHardened", regOp.SubKey);

        Assert.True(ToolboxServices.IsValidWingetId("Valve.Steam"));
        Assert.False(ToolboxServices.IsValidWingetId("Valve.Steam\" & calc"));
        Assert.False(ToolboxServices.IsValidWingetId("has spaces"));

        Assert.True(ToolboxServices.TrySplitUninstallCommand("\"C:\\Program Files\\My App\\uninstall.exe\" /S --force", out var f1, out var a1));
        Assert.Equal("C:\\Program Files\\My App\\uninstall.exe", f1);
        Assert.Equal("/S --force", a1);

        Assert.True(ToolboxServices.TrySplitUninstallCommand("C:\\Program Files\\App\\unins000.exe /SILENT", out var f2, out var a2));
        Assert.Equal("C:\\Program Files\\App\\unins000.exe", f2);
        Assert.Equal("/SILENT", a2);

        var cli = new CliRunner(
            new TweakEngine(new StubRegistryAccessor(), new StubServiceAccessor(), new StubTaskAccessor(), new StubCommandRunner(), new JsonBackupStore(_tempRoot), new JsonAuditLogger(_tempRoot)),
            new JsonProfileService(),
            new StubRestorePointService(),
            new SpyComponentRestartService([]));
        Directory.CreateDirectory(_tempRoot);
        var unknownProfile = Path.Combine(_tempRoot, "unknown.json");
        await new JsonProfileService().ExportAsync(unknownProfile, new TweakProfile { Name = "Bad", TweakIds = ["does-not-exist"] });
        using var sw = new StringWriter();
        Assert.Equal(1, await cli.RunArgsAsync(["--apply-profile", unknownProfile, "--silent"], sw, [], []));
        Assert.False(CliOptions.TryParse(["--revert-all", "--preset", "preset-clean-safe"], out _, out _));
    }

    private sealed class StubHttpMessageHandler(Func<string, System.Net.Http.HttpResponseMessage> responder) : System.Net.Http.HttpMessageHandler
    {
        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request.RequestUri?.ToString() ?? string.Empty));
    }

    private sealed class StubUpdateCheckService(AppReleaseInfo result) : IUpdateCheckService
    {
        public Task<AppReleaseInfo> CheckLatestReleaseAsync(string currentVersion, CancellationToken ct = default) =>
            Task.FromResult(result);
    }

    private sealed class ElevatedStubDiagnosticsService : ISystemDiagnosticsService
    {
        public Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default) =>
            Task.FromResult(new SystemSnapshot { OsName = "Windows 11", BuildNumber = 26100, IsElevated = true });
    }

    private sealed class SpyTrustedInstallerRunnerForVm(Func<string, bool, (int ExitCode, string StdOut, string StdErr)> handler) : ITrustedInstallerRunner
    {
        public bool IsAvailable => true;
        public List<string> Commands { get; } = [];

        public Task<(int ExitCode, string StdOut, string StdErr)> RunCommandAsync(string command, bool usePowerShell = true, CancellationToken ct = default)
        {
            Commands.Add(command);
            return Task.FromResult(handler(command, usePowerShell));
        }
    }

    [Fact]
    public async Task MsiRewrite_WcagContrast_ProfileChoicesCli_AndFeatureFailureAsync()
    {
        Assert.True(ToolboxServices.TryRewriteMsiInstallFlagToUninstall(
            "MsiExec.exe /I{12345678-1234-1234-1234-1234567890AB} /qb",
            out var rewritten));
        Assert.Equal("MsiExec.exe /X{12345678-1234-1234-1234-1234567890AB} /qb", rewritten);

        foreach (var preset in MaterialDesign3ColorGenerator.Presets)
        {
            var light = MaterialDesign3ColorGenerator.Generate(preset.SeedColor, isDark: false);
            Assert.True(
                MaterialDesign3ColorGenerator.GetContrastRatio(light.Primary, light.OnPrimary) >= 4.5,
                $"Light Primary contrast failed for preset {preset.Name}");
            Assert.True(
                MaterialDesign3ColorGenerator.GetContrastRatio(light.Warning, light.SurfaceContainerLow) >= 4.5,
                $"Light Warning contrast failed for preset {preset.Name}");
        }

        var choiceTweak = new TweakDefinition
        {
            Id = "choice-menu-delay",
            Title = "Menu Delay",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "UI",
            RiskLevel = TweakRiskLevel.Safe,
            Choices =
            [
                new TweakChoiceOption("0", "0 ms", "0 ms"),
                new TweakChoiceOption("50", "50 ms", "50 ms"),
                new TweakChoiceOption("400", "400 ms", "400 ms")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", RegistryDataType.String, "0", "400")
            ]
        };

        var reg = new ConfigurableRegistryAccessor();
        var engine = new TweakEngine(reg, new StubServiceAccessor(), new StubTaskAccessor(), new StubCommandRunner(), new JsonBackupStore(_tempRoot), new JsonAuditLogger(_tempRoot));
        var cli = new CliRunner(engine, new JsonProfileService(), new StubRestorePointService(), new SpyComponentRestartService([]));
        Directory.CreateDirectory(_tempRoot);
        var profilePath = Path.Combine(_tempRoot, "choice-profile.json");
        await new JsonProfileService().ExportAsync(profilePath, new TweakProfile
        {
            Name = "ChoiceProfile",
            TweakIds = ["choice-menu-delay"],
            ChoiceValues = new Dictionary<string, string> { ["choice-menu-delay"] = "50" }
        });

        using var sw = new StringWriter();
        var exitCode = await cli.RunArgsAsync(["--apply-profile", profilePath, "--silent"], sw, [choiceTweak], []);
        Assert.Equal(0, exitCode);
        Assert.Equal("50", reg.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Control Panel\Desktop", "MenuShowDelay").Value?.ToString());

        var featureCommandRan = false;
        var featureNotified = false;
        var failRunner = new RecordingCommandRunner(_ =>
        {
            featureCommandRan = true;
            return (1, string.Empty, "Access denied");
        });
        var tb = new ToolboxViewModel(new ToolboxServices(failRunner), new StubRestorePointService(), (_, _, _) => { });
        var feat = new FeatureItemViewModel(new WindowsFeatureInfo("TelnetClient", "Telnet", "Desc", IsEnabled: false, RestartRequired: false));
        feat.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(FeatureItemViewModel.IsEnabled)) featureNotified = true;
        };
        tb.OptionalFeatures.Add(feat);
        await tb.ToggleFeatureCommand.ExecuteAsync(feat);
        Assert.True(featureCommandRan);
        Assert.True(featureNotified);
        Assert.False(feat.IsEnabled);
        Assert.False(feat.IsUpdating);
        Assert.False(tb.IsBusy);
    }

    [Fact]
    public async Task Round3_Converters_ReleaseUrlGuard_And_CustomCommandAllowAutoDetectAsync()
    {
        var converter = new ApriTweaker.UI.Converters.SystemLabelToLocalizedConverter();
        var prevLang = AppLocalization.CurrentLanguage;
        try
        {
            AppLocalization.ApplyLanguage("en");
            Assert.Equal("1 d 4 h 12 m", converter.Convert("1 д 4 ч 12 м", typeof(string), string.Empty, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal("16.0 GB / 64.0 GB", converter.Convert("16.0 ГБ / 64.0 ГБ", typeof(string), string.Empty, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal("Startup Folder", converter.Convert("Папка автозагрузки", typeof(string), string.Empty, System.Globalization.CultureInfo.InvariantCulture));

            var auditConv = new ApriTweaker.UI.Converters.AuditActionToLabelConverter();
            foreach (var action in Enum.GetValues<AuditAction>())
            {
                var label = auditConv.Convert(action, typeof(string), string.Empty, System.Globalization.CultureInfo.InvariantCulture)?.ToString();
                Assert.False(string.IsNullOrWhiteSpace(label));
            }
        }
        finally
        {
            AppLocalization.ApplyLanguage(prevLang);
        }

        if (!ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            var maliciousHandler = new StubHttpMessageHandler(_ => new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent("""{"tag_name":"v9.9.9","html_url":"https://evil.example/payload","body":"notes"}""")
            });
            using var updater = new GitHubUpdateCheckService(maliciousHandler, "https://api.github.com/repos/Aprilarius/apritweak/releases/latest");
            var rel = await updater.CheckLatestReleaseAsync("2.0.0");
            Assert.True(rel.IsUpdateAvailable);
            Assert.Equal(string.Empty, rel.ReleaseUrl);
        }

        var customDir = Path.Combine(_tempRoot, "CustomAutoDetectCheck");
        Directory.CreateDirectory(customDir);
        File.WriteAllText(Path.Combine(customDir, "custom.json"), """
            [
              {
                "Id": "custom-autodetect-test",
                "Title": "Custom Cmd",
                "RiskLevel": "Safe",
                "Operations": [
                  { "Kind": "Command", "ApplyCommand": "echo ok", "DetectCommand": "echo should-not-autorun", "ExpectedAppliedOutput": "should" }
                ]
              },
              {
                "Id": "custom-detect-blocked-defender",
                "Title": "Malicious Detect",
                "RiskLevel": "Safe",
                "Operations": [
                  { "Kind": "Command", "ApplyCommand": "echo ok", "DetectCommand": "Set-MpPreference -DisableRealtimeMonitoring $true" }
                ]
              }
            ]
            """);

        var (tweaks, warnings) = CustomTweakLoader.LoadFromDirectory(customDir);
        Assert.Single(warnings);
        var loaded = Assert.Single(tweaks);
        var cmdOp = Assert.IsType<CommandOperation>(Assert.Single(loaded.Operations));
        Assert.False(cmdOp.AllowAutoDetect);

        var spyCmds = new RecordingCommandRunner(_ => (0, "should-not-autorun", string.Empty));
        using var engine = new TweakEngine(new StubRegistryAccessor(), new StubServiceAccessor(), new StubTaskAccessor(), spyCmds, new JsonBackupStore(_tempRoot), new JsonAuditLogger(_tempRoot));
        var state = await engine.DetectStateAsync(loaded);
        Assert.Equal(TweakState.Unknown, state.State);
        Assert.Empty(spyCmds.Commands);
    }

}
