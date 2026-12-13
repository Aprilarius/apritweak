using System.IO;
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
public sealed class Round4HardeningTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly List<MainViewModel> _createdViewModels = [];

    public Round4HardeningTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ApriTweakerR4Tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        foreach (var vm in _createdViewModels)
        {
            vm.Cleanup();
        }
        AppLocalization.ApplyLanguage("ru");
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task MainViewModel_CreateRestoreAndConfirmPreset_AppliesTweaksAfterRestorePoint()
    {
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        var tasks = new MemoryTaskAccessor();
        var runner = new QueueCommandRunner();
        runner.Enqueue(0, "ok", ""); // RestorePointService Checkpoint-Computer succeeds

        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, services, tasks, runner, backups, audit, osBuildOverride: 26100);
        var vm = new MainViewModel(
            engine,
            new NoopDiagnosticsService(),
            new RestorePointService(runner, audit),
            backups,
            audit,
            new JsonProfileService(),
            new NoopFileDialogService(),
            new ToolboxServices(runner),
            new M3ThemeService(registry, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(Path.Combine(_tempRoot, "hosts"), Path.Combine(_tempRoot, "backups")),
            new JsonFavoritesStore(_tempRoot));
        _createdViewModels.Add(vm);

        var preset = TweakCatalog.GetPresets().First();
        vm.OpenPresetPreviewCommand.Execute(preset);
        Assert.True(vm.IsPresetPreviewOpen);

        await vm.CreateRestoreAndConfirmPresetCommand.ExecuteAsync(null);

        Assert.False(vm.IsBatchRunning);
        Assert.Equal(string.Empty, vm.BatchStatusText);

        var presetDefs = preset.TweakIds
            .Select(id => TweakCatalog.GetAll().FirstOrDefault(t => t.Id == id))
            .Where(t => t is not null)
            .Cast<TweakDefinition>()
            .ToList();
        var snapshots = await engine.DetectAllAsync(presetDefs);
        var appliedCount = snapshots.Values.Count(s => s.State == TweakState.Applied);
        Assert.True(appliedCount > 0, "Expected preset tweaks to be applied after creating restore point.");
    }

    [Fact]
    public async Task CliRunner_Help_DuplicateFlags_RestorePointFailure_And_OrderPreservation()
    {
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        var tasks = new MemoryTaskAccessor();
        var runner = new QueueCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, services, tasks, runner, backups, audit, osBuildOverride: 26100);
        var profiles = new JsonProfileService();
        var restorePoints = new RestorePointService(runner, audit);
        var restarts = new WindowsComponentRestartService(runner);
        var cli = new CliRunner(engine, profiles, restorePoints, restarts);

        Assert.Equal(0, await cli.RunArgsAsync(["--help"]));
        Assert.Equal(1, await cli.RunArgsAsync(["--preset", "gaming", "--preset", "minimal"]));

        var profilePath = Path.Combine(_tempRoot, "profile.json");
        await profiles.ExportAsync(profilePath, new TweakProfile
        {
            Name = "OrderTest",
            TweakIds = ["ui-show-file-extensions", "ui-show-hidden-files"]
        });
        Assert.Equal(1, await cli.RunArgsAsync(["--apply-profile", profilePath, "--apply-profile", profilePath]));

        runner.Enqueue(1, "", "Restore point disabled");
        var rpAbortCode = await cli.RunArgsAsync(["--apply-profile", profilePath, "--restore-point", "--silent"]);
        Assert.Equal(1, rpAbortCode);

        var extTweak = TweakCatalog.GetAll().First(t => t.Id == "ui-show-file-extensions");
        Assert.Equal(TweakState.Default, (await engine.DetectStateAsync(extTweak)).State);

        var okCode = await cli.RunArgsAsync(["--apply-profile", profilePath, "--silent"]);
        Assert.Equal(0, okCode);
        Assert.Equal(TweakState.Applied, (await engine.DetectStateAsync(extTweak)).State);
    }

    [Fact]
    public void CatalogLocalization_FallsBackToBaseText_WhenMissingFromEnglishBundle()
    {
        var tweak = new TweakDefinition
        {
            Id = "nonexistent-loc-test-id",
            Title = "Заголовок",
            Description = "Описание",
            Category = TweakCategory.System,
            Subcategory = "Подкатегория",
            Details = "Детали",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = []
        };

        var localized = CatalogLocalization.GetTweakText(tweak, "en");
        Assert.Equal("Заголовок", localized.Title);
        Assert.Equal("Описание", localized.Description);
        Assert.Equal("Подкатегория", localized.Subcategory);
        Assert.Equal("Детали", localized.Details);

        var preset = CatalogLocalization.LocalizePreset(
            new TweakPreset("nonexistent-preset", "Пресет", "Описание", "Hint", TweakRiskLevel.Safe, []),
            "en");
        Assert.Equal("Пресет", preset.Name);
        Assert.Equal("Описание", preset.Description);

        var dns = CatalogLocalization.LocalizeDns(
            new DnsProviderInfo("nonexistent-dns", "DNS", "Быстрый", "1.1.1.1", "1.0.0.1", "::1", "::2", false),
            "en");
        Assert.Equal("DNS", dns.Name);
        Assert.Equal("Быстрый", dns.Description);

        var feat = CatalogLocalization.LocalizeFeature(
            new WindowsFeatureInfo("nonexistent-feat", "Компонент", "Описание", false, false),
            "en");
        Assert.Equal("Компонент", feat.DisplayName);
        Assert.Equal("Описание", feat.Description);

        var winget = CatalogLocalization.LocalizeWinget(
            new WingetAppInfo("Nonexistent.App.Id", "Пакет", "Категория", "Описание"),
            "en");
        Assert.Equal("Категория", winget.Category);
        Assert.Equal("Описание", winget.Description);
    }

    [Fact]
    public async Task WindowsComponentRestartService_FlushesDnsForNetworkTweak()
    {
        var runner = new QueueCommandRunner();
        runner.Enqueue(0, "Successfully flushed", "");
        var service = new WindowsComponentRestartService(runner);

        var netTweak = new TweakDefinition
        {
            Id = "net-dns-test",
            Title = "Net",
            Description = "Net",
            Category = TweakCategory.Network,
            Subcategory = "DNS",
            RiskLevel = TweakRiskLevel.Safe,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "Test", RegistryDataType.DWord, 1, 0)
            ]
        };

        var restarted = await service.RestartForTweaksAsync([netTweak]);
        Assert.Contains("DnsCache", restarted);
    }

    [Fact]
    public void EnvironmentPathService_HandlesUncAndEnvVariablesSafely()
    {
        var userPath = @"%SystemRoot%\System32;%NONEXISTENT_VAR_9999%\bin;\\server\share";
        var written = string.Empty;
        var svc = new EnvironmentPathService(
            target => target == EnvironmentVariableTarget.User ? userPath : string.Empty,
            (_, val) => written = val,
            path => path.StartsWith(@"\\server\share", StringComparison.OrdinalIgnoreCase)
                 || path.Contains("System32", StringComparison.OrdinalIgnoreCase));

        var entries = svc.GetAllEntries();
        Assert.Equal(3, entries.Count);
        Assert.True(entries[0].ExistsOnDisk);
        Assert.False(entries[1].ExistsOnDisk);
        Assert.True(entries[2].ExistsOnDisk);

        svc.AddEntry(@"C:\Tools\Bin\", EnvironmentVariableTarget.User);
        Assert.Contains(@"C:\Tools\Bin", written);
    }

    [Fact]
    public async Task JsonAuditLogger_Logs_QuarantinesCorruptLines_And_Clears()
    {
        var logger = new JsonAuditLogger(_tempRoot);
        await logger.LogAsync(new AuditLogEntry
        {
            TweakId = "t1",
            TweakTitle = "Tweak 1",
            Action = AuditAction.Apply,
            PreviousState = TweakState.Default,
            ResultState = TweakState.Applied,
            Success = true,
            Message = "ok"
        });

        var entries = await logger.GetEntriesAsync();
        Assert.Single(entries);

        var auditDir = Path.Combine(_tempRoot, "AuditLog");
        var logPath = Path.Combine(auditDir, "audit-log.json");
        await File.WriteAllTextAsync(logPath, "{corrupt json");

        var recovered = await logger.GetEntriesAsync();
        Assert.Empty(recovered);
        Assert.NotEmpty(Directory.GetFiles(auditDir, "audit-log.json.corrupt.*.bak"));

        await logger.ClearAsync();
        Assert.Empty(await logger.GetEntriesAsync());
    }

    [Fact]
    public void PowerShellHelper_ChecksLastExitCode_ForPowerShellCommands()
    {
        var tweak = new TweakDefinition
        {
            Id = "ps-exitcode-test",
            Title = "Test",
            Description = "Test",
            Category = TweakCategory.System,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Advanced,
            Operations =
            [
                new CommandOperation("fsutil behavior set disablelastaccess 1", "", UsePowerShell: true)
            ]
        };

        var script = TrustedInstallerGuard.BuildPowerShellScript(tweak);
        Assert.Contains("$global:LASTEXITCODE = 0", script);
        Assert.Contains("if ($LASTEXITCODE -ne 0)", script);
    }

    [Fact]
    public async Task ToolboxServices_BlocksProtectedSecurityServices()
    {
        var runner = new QueueCommandRunner();
        var toolbox = new ToolboxServices(runner);

        var (modeOk, _) = await toolbox.SetWindowsServiceModeAsync("WinDefend", ServiceStartModeValue.Disabled);
        Assert.False(modeOk);

        var (toggleOk, _) = await toolbox.ToggleWindowsServiceStateAsync("SecurityHealthService", start: false);
        Assert.False(toggleOk);
    }

    [Fact]
    public async Task CommandRunnerDefaultMethod_RejectsCmdMetacharactersInArguments()
    {
        ICommandRunner runner = new QueueCommandRunner();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            runner.RunExecutableAsync("sc.exe", ["config", "wuauserv&calc.exe"]));
    }

    [Fact]
    public void CustomTweakLoader_AcceptsEnglishOnlyChoices_And_RejectsUndefinedEnums()
    {
        var customDir = Path.Combine(_tempRoot, "custom-tweaks");
        Directory.CreateDirectory(customDir);

        File.WriteAllText(Path.Combine(customDir, "en-only-choice.json"), """
        {
          "Id": "custom-en-choice",
          "Title": "English Choice Tweak",
          "Category": "Interface",
          "RiskLevel": "Safe",
          "Choices": [
            { "Value": 1, "LabelEn": "Option One" }
          ],
          "Operations": [
            {
              "Kind": "registry",
              "Hive": "CurrentUser",
              "SubKey": "Software\\ApriTest",
              "ValueName": "Mode",
              "ValueType": "DWord",
              "AppliedValue": 1
            }
          ]
        }
        """);

        File.WriteAllText(Path.Combine(customDir, "bad-enum.json"), """
        {
          "Id": "custom-bad-enum",
          "Title": "Bad Enum",
          "Category": 999,
          "RiskLevel": "Safe",
          "Operations": [
            {
              "Kind": "registry",
              "Hive": "CurrentUser",
              "SubKey": "Software\\ApriTest",
              "ValueName": "Mode",
              "ValueType": "DWord",
              "AppliedValue": 1
            }
          ]
        }
        """);

        var (loaded, warnings) = CustomTweakLoader.LoadFromDirectory(customDir);
        var enChoice = Assert.Single(loaded, t => t.Id == "custom-en-choice");
        Assert.Single(enChoice.Choices);
        Assert.Equal("Option One", enChoice.Choices[0].LabelRu);
        Assert.Equal("Option One", enChoice.Choices[0].LabelEn);
        Assert.DoesNotContain(loaded, t => t.Id == "custom-bad-enum");
        Assert.NotEmpty(warnings);
    }

    [Fact]
    public async Task CliRunner_HandlesNullTweakIds_And_RejectsEmptyOptionValue()
    {
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        var tasks = new MemoryTaskAccessor();
        var runner = new QueueCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, services, tasks, runner, backups, audit, osBuildOverride: 26100);
        var profiles = new JsonProfileService();
        var cli = new CliRunner(engine, profiles, new RestorePointService(runner, audit), new WindowsComponentRestartService(runner));

        Assert.Equal(1, await cli.RunArgsAsync(["--apply-profile", "   ", "--preset", "gaming"]));

        var nullIdsPath = Path.Combine(_tempRoot, "null-ids.json");
        await File.WriteAllTextAsync(nullIdsPath, """{"Name":"NullIds","TweakIds":null,"ChoiceValues":null}""");
        Assert.Equal(1, await cli.RunArgsAsync(["--apply-profile", nullIdsPath, "--silent"]));
    }

    [Fact]
    public async Task BackupsHistoryViewModel_RevertNotifiesRestartRequired()
    {
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        var tasks = new MemoryTaskAccessor();
        var runner = new QueueCommandRunner();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        var engine = new TweakEngine(registry, services, tasks, runner, backups, audit, osBuildOverride: 26100);

        var restartTweak = new TweakDefinition
        {
            Id = "restart-tweak-test",
            Title = "Restart Tweak",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\ApriTest", "Flag", RegistryDataType.DWord, 1, 0)
            ]
        };

        var applyRes = await engine.ApplyAsync(restartTweak);
        Assert.True(applyRes.Success);

        var restartNotified = false;
        var bh = new BackupsHistoryViewModel(
            backups,
            audit,
            engine,
            new JsonProfileService(),
            new NoopFileDialogService(),
            [restartTweak],
            () => Task.CompletedTask,
            (_, _, _) => { },
            onRestartRequired: () => restartNotified = true);

        await bh.LoadAsync();
        Assert.Single(bh.Backups);
        await bh.RevertBackupCommand.ExecuteAsync(bh.Backups[0]);
        Assert.True(restartNotified);
    }

    [Fact]
    public void DefenderSettingsViewModel_HasFourOrderedAchillesOptions_And_EnablesViewBlockInScript()
    {
        var vm = new DefenderSettingsViewModel(new NoopFileDialogService(), (_, _, _) => { });

        Assert.Equal(["1", "2", "3", "4"], vm.VisibleActions.Select(a => a.KeyCode).ToArray());

        if (!ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            var defaultScript = vm.BuildConfiguredScript(enableViewBlock: false);
            Assert.Contains("::Set ViewBlock=1", defaultScript);

            var fullScript = vm.BuildConfiguredScript(enableViewBlock: true);
            Assert.Contains("\r\nset ViewBlock=1\r\n", fullScript);
        }

        vm.DefendnotAvName = "Custom AV";
        vm.DefendnotSilent = true;
        vm.DefendnotDisableAutorun = true;
        vm.DefendnotFirewall = true;
        var dnotEnable = vm.BuildDefendnotPowerShellCommand(disable: false);
        Assert.Contains("--name 'Custom AV'", dnotEnable);
        Assert.Contains("--silent", dnotEnable);
        Assert.Contains("--disable-autorun", dnotEnable);
        Assert.Contains("--firewall", dnotEnable);

        var dnotDisable = vm.BuildDefendnotPowerShellCommand(disable: true);
        Assert.Contains(") --disable", dnotDisable);

        Assert.Equal(["Y", "A", "S"], vm.RemoverActions.Select(a => a.KeyCode).ToArray());

        vm.SelectTabCommand.Execute(DefenderSettingsTab.Defendnot);
        Assert.Equal(DefenderSettingsTab.Defendnot, vm.ActiveTab);
    }

    [Fact]
    public async Task WindowsUpdateViewModel_Pause_Disable_Enable_And_Policies_WorkInMemory()
    {
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        services.SetStartMode("wuauserv", ServiceStartModeValue.Manual);
        services.SetStartMode("UsoSvc", ServiceStartModeValue.Automatic);
        services.SetStartMode("WaaSMedicSvc", ServiceStartModeValue.Manual);
        var runner = new QueueCommandRunner();

        var wu = new WindowsUpdateViewModel(registry, services, runner, (_, _, _) => { });
        Assert.Equal(7, wu.Policies.Count);
        Assert.Contains(wu.Policies, p => p.Id == "exclude-drivers");
        Assert.Contains(wu.Policies, p => p.Id == "disable-driver-auto-search");

        await wu.PauseUpdatesDaysCommand.ExecuteAsync("365");
        var expiry = registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime");
        Assert.True(expiry.Exists);

        await wu.ClearPauseCommand.ExecuteAsync(null);
        Assert.False(registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime").Exists);

        if (!ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            await wu.DisableUpdatesCompletelyCommand.ExecuteAsync(null);
            Assert.Equal(ServiceStartModeValue.Disabled, services.GetStartMode("wuauserv"));
            Assert.Equal(1, registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate").Value);

            await wu.EnableUpdatesDefaultCommand.ExecuteAsync(null);
            Assert.Equal(ServiceStartModeValue.Manual, services.GetStartMode("wuauserv"));
            Assert.False(registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate").Exists);
        }
    }

    [Fact]
    public void AllXamlStaticAndDynamicResources_ExistInProjectDictionaries()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ApriTweaker.slnx")))
        {
            dir = dir.Parent;
        }
        Assert.NotNull(dir);

        var uiDir = Path.Combine(dir!.FullName, "src", "ApriTweaker.UI");
        var xamlFiles = Directory.GetFiles(uiDir, "*.xaml", SearchOption.AllDirectories);
        var defined = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in xamlFiles)
        {
            var text = File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"x:Key=""([^""]+)"""))
            {
                defined.Add(m.Groups[1].Value);
            }
        }

        var missing = new List<string>();
        foreach (var file in xamlFiles)
        {
            var text = File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\{(?:StaticResource|DynamicResource)\s+([^\}\s,]+)"))
            {
                var key = m.Groups[1].Value;
                if (!defined.Contains(key))
                {
                    missing.Add($"{Path.GetFileName(file)} -> {key}");
                }
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public async Task GlobalAuditRegressions_DefendnotEscaping_WuStopError_Base64Binary_And_SemVer()
    {
        // 1. Defendnot single-quoted escaping prevents PowerShell subexpression evaluation
        var defVm = new DefenderSettingsViewModel(new NoopFileDialogService(), (_, _, _) => { });
        defVm.DefendnotAvName = "AV'$(calc)";
        var dnotCmd = defVm.BuildDefendnotPowerShellCommand(disable: false);
        Assert.Contains("--name 'AV''$(calc)'", dnotCmd);

        // 2. WindowsUpdateViewModel.StopUpdateServicesAsync surfaces non-zero sc.exe failure
        var registry = new MemoryRegistryAccessor();
        var services = new MemoryServiceAccessor();
        var runner = new QueueCommandRunner();
        runner.Enqueue(5, "", "Access is denied");
        string? lastSnackbar = null;
        var wu = new WindowsUpdateViewModel(registry, services, runner, (msg, _, _) => lastSnackbar = msg);
        await wu.StopUpdateServicesCommand.ExecuteAsync(null);
        Assert.NotNull(lastSnackbar);
        Assert.Contains(ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild ? "Store" : "Access is denied", lastSnackbar);

        // 3. CustomTweakLoader supports Base64 Binary values
        var b64Dir = Path.Combine(_tempRoot, "custom-b64");
        Directory.CreateDirectory(b64Dir);
        File.WriteAllText(Path.Combine(b64Dir, "b64.json"), """
        {
          "Id": "custom-b64-bin",
          "Title": "B64 Bin",
          "Category": "System",
          "RiskLevel": "Safe",
          "Operations": [
            {
              "Kind": "registry",
              "Hive": "CurrentUser",
              "SubKey": "Software\\ApriTest",
              "ValueName": "BinVal",
              "ValueType": "Binary",
              "AppliedValue": "AQIDBA=="
            }
          ]
        }
        """);
        var (loaded, _) = CustomTweakLoader.LoadFromDirectory(b64Dir);
        var regOp = Assert.IsType<RegistryOperation>(Assert.Single(loaded).Operations[0]);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, Assert.IsType<byte[]>(regOp.AppliedValue));

        // 4. ProcessCommandRunner.RunExecutableAsync rejects blank executable
        var procRunner = new ProcessCommandRunner();
        await Assert.ThrowsAsync<ArgumentException>(() => procRunner.RunExecutableAsync("   ", []));

        // 5. GitHubUpdateCheckService SemVer prerelease precedence: 2.1.0 > 2.1.0-rc.1
        Assert.True(GitHubUpdateCheckService.IsNewerVersion("2.1.0", "2.1.0-rc.1"));
        Assert.False(GitHubUpdateCheckService.IsNewerVersion("2.1.0-rc.1", "2.1.0"));
    }

    private sealed class MemoryRegistryAccessor : IRegistryAccessor
    {
        private readonly Dictionary<string, (RegistryDataType Type, object Value)> _store = new(StringComparer.OrdinalIgnoreCase);

        private static string Key(RegistryHiveKind h, RegistryBitness v, string sub, string val) => $"{h}|{v}|{sub}|{val}";

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _store.TryGetValue(Key(hive, view, subKey, valueName), out var entry)
                ? new RegistryReadResult(true, entry.Type, entry.Value)
                : new RegistryReadResult(false, null, null);

        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) =>
            _store[Key(hive, view, subKey, valueName)] = (dataType, value);

        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _store.Remove(Key(hive, view, subKey, valueName));
    }

    private sealed class MemoryServiceAccessor : IServiceAccessor
    {
        private readonly Dictionary<string, ServiceStartModeValue> _modes = new(StringComparer.OrdinalIgnoreCase);

        public bool Exists(string serviceName) => _modes.ContainsKey(serviceName);
        public ServiceStartModeValue? GetStartMode(string serviceName) => _modes.TryGetValue(serviceName, out var m) ? m : null;
        public void SetStartMode(string serviceName, ServiceStartModeValue startMode) => _modes[serviceName] = startMode;
    }

    private sealed class MemoryTaskAccessor : IScheduledTaskAccessor
    {
        private readonly Dictionary<string, bool> _tasks = new(StringComparer.OrdinalIgnoreCase);

        public Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default) =>
            Task.FromResult<bool?>(_tasks.TryGetValue($"{taskPath}{taskName}", out var e) ? e : null);

        public Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
        {
            _tasks[$"{taskPath}{taskName}"] = enabled;
            return Task.CompletedTask;
        }
    }

    private sealed class QueueCommandRunner : ICommandRunner
    {
        private readonly Queue<(int ExitCode, string StdOut, string StdErr)> _responses = new();

        public void Enqueue(int exitCode, string stdOut, string stdErr) =>
            _responses.Enqueue((exitCode, stdOut, stdErr));

        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
            string command,
            bool usePowerShell = false,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(_responses.Count > 0 ? _responses.Dequeue() : (0, string.Empty, string.Empty));
        }

        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(_responses.Count > 0 ? _responses.Dequeue() : (0, string.Empty, string.Empty));
        }
    }

    private sealed class NoopDiagnosticsService : ISystemDiagnosticsService
    {
        public Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default) =>
            Task.FromResult(new SystemSnapshot { OsName = "Windows 11", BuildNumber = 26100 });
    }

    private sealed class NoopFileDialogService : IFileDialogService
    {
        public string? PickSaveJsonPath(string defaultFileName) => null;
        public string? PickOpenJsonPath() => null;
        public string? PickSaveHtmlPath(string defaultFileName) => null;
        public string? PickSavePs1Path(string defaultFileName) => null;
        public string? PickFolder(string? initialDirectory = null) => null;
    }

    [Fact]
    public async Task ToolboxViewModel_CommandExceptions_ReportErrorAndResetBusyState()
    {
        var runner = new ThrowingCommandRunner(new System.ComponentModel.Win32Exception("winget.exe missing"));
        var snackbars = new List<string>();
        var vm = new ToolboxViewModel(
            new ToolboxServices(runner),
            new NoopRestorePointService(),
            (msg, _, _) => snackbars.Add(msg),
            fileDialogs: new NoopFileDialogService());

        vm.WingetOnlineQuery = "7zip";
        await vm.SearchWingetOnlineCommand.ExecuteAsync(null);

        Assert.False(vm.IsBusy);
        Assert.NotEmpty(snackbars);
        Assert.Contains("winget.exe missing", snackbars[^1]);
        if (System.Windows.Application.Current is null)
        {
            Assert.Contains("[Error]", vm.ConsoleOutput);
            Assert.Contains("winget.exe missing", vm.ConsoleOutput);
        }

        snackbars.Clear();
        await vm.RefreshInstalledWingetCommand.ExecuteAsync(null);
        Assert.NotEmpty(snackbars);
        Assert.Contains("winget.exe missing", snackbars[^1]);
    }

    private sealed class ThrowingCommandRunner(Exception exception) : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
            string command,
            bool usePowerShell = false,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default) => Task.FromException<(int, string, string)>(exception);

        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default) => Task.FromException<(int, string, string)>(exception);
    }

    private sealed class NoopRestorePointService : IRestorePointService
    {
        public Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default) =>
            Task.FromResult((true, "OK"));
    }
}
