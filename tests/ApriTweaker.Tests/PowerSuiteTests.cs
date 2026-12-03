using System.IO;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.ViewModels;

namespace ApriTweaker.Tests;

[Collection("AppState")]
public sealed class PowerSuiteTests : IDisposable
{
    private readonly string _tempRoot;

    public PowerSuiteTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ApriTweakerPowerSuite_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        AppDataPaths.ResetForTesting();
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void US1_PortableMode_FlagDetection_And_CliPortableHandling()
    {
        Assert.False(CliOptions.ShouldRunCli(["--portable"]));
        Assert.True(CliOptions.ShouldRunCli(["--portable", "--preset", "preset-clean-safe"]));
        Assert.True(CliOptions.TryParse(["--portable", "--preset", "preset-clean-safe"], out var opts, out var err));
        Assert.Null(err);
        Assert.True(opts.Portable);
        Assert.Equal("preset-clean-safe", opts.PresetId);

        var portableBase = Path.Combine(_tempRoot, "PortableApp");
        Directory.CreateDirectory(portableBase);
        File.WriteAllText(Path.Combine(portableBase, "portable.flag"), "");

        AppDataPaths.Initialize(forcePortable: false, baseDirectoryOverride: portableBase);
        Assert.True(AppDataPaths.IsPortable);
        Assert.False(AppDataPaths.PortableFallbackOccurred);
        Assert.Equal(Path.Combine(portableBase, "Data"), AppDataPaths.GetRootDirectory());

        var presets = TweakCatalog.GetPresets("en");
        var sysadmin = Assert.Single(presets, p => p.Id == "preset-sysadmin-hardening");
        Assert.Equal(16, sysadmin.TweakIds.Count);
        Assert.Contains("Sysadmin", sysadmin.Name);
    }

    [Fact]
    public async Task US2_NetworkPorts_FirewallRules_And_HostValidation()
    {
        Assert.True(SecurityGuard.IsValidHostOrIp("1.1.1.1"));
        Assert.True(SecurityGuard.IsValidHostOrIp("github.com"));
        Assert.False(SecurityGuard.IsValidHostOrIp("-n 1 127.0.0.1 & calc"));
        Assert.True(SecurityGuard.IsValidPort(443));
        Assert.False(SecurityGuard.IsValidPort(0));
        Assert.False(SecurityGuard.IsValidPort(70000));

        const string portsJson = """
            [
              { "Protocol": "TCP", "LocalAddress": "0.0.0.0", "LocalPort": 443, "RemoteAddress": "0.0.0.0", "RemotePort": 0, "State": "Listen", "ProcessId": 1234, "ProcessName": "nginx", "ExecutablePath": "C:\\nginx\\nginx.exe" }
            ]
            """;
        var ports = NetworkInspectorService.ParsePortsJson(portsJson);
        var entry = Assert.Single(ports);
        Assert.Equal("TCP", entry.Protocol);
        Assert.Equal(443, entry.LocalPort);
        Assert.Equal("nginx", entry.ProcessName);

        const string fwJson = """
            [
              { "RuleName": "ApriTweaker_Block_TestApp_Out", "Direction": "Outbound", "Enabled": true, "ProgramPath": "C:\\Apps\\TestApp.exe" },
              { "RuleName": "Foreign_Rule", "Direction": "Outbound", "Enabled": true, "ProgramPath": "C:\\Apps\\Other.exe" }
            ]
            """;
        var rules = FirewallRuleService.ParseRulesJson(fwJson);
        var managed = Assert.Single(rules);
        Assert.Equal("ApriTweaker_Block_TestApp_Out", managed.RuleName);

        var fwService = new FirewallRuleService(new StubRunner());
        var (ok, _) = await fwService.RemoveApplicationRulesAsync("Windows_Defender_Rule");
        Assert.False(ok);

        // Verify idempotent delete-before-add prevents duplicate firewall rules
        var recorded = new List<(string Exe, string Args)>();
        var recRunner = new RecordingRunner(recorded);
        var fakeExe = Path.Combine(_tempRoot, "MyApp.exe");
        File.WriteAllBytes(fakeExe, [0x4D, 0x5A]);
        var recFw = new FirewallRuleService(recRunner);
        var (blockOk, _) = await recFw.BlockApplicationAsync(fakeExe);
        Assert.True(blockOk);
        Assert.Equal(4, recorded.Count);
        Assert.Contains("delete", recorded[0].Args);
        Assert.Contains("delete", recorded[1].Args);
        Assert.Contains("add", recorded[2].Args);
        Assert.Contains("add", recorded[3].Args);
    }

    [Fact]
    public async Task US3_ScheduledTasks_Drivers_And_CrashDiagnostics()
    {
        const string tasksJson = """
            [
              { "TaskPath": "\\Microsoft\\Windows\\Windows Defender\\", "TaskName": "Windows Defender Scheduled Scan", "State": "Ready", "Author": "Microsoft" },
              { "TaskPath": "\\Microsoft\\Windows\\Customer Experience Improvement Program\\", "TaskName": "Consolidator", "State": "Disabled", "Author": "Microsoft" }
            ]
            """;
        var tasks = ScheduledTaskInspectorService.ParseTasksJson(tasksJson);
        Assert.Equal(2, tasks.Count);
        Assert.True(tasks.Single(t => t.TaskName.Contains("Defender")).IsProtectedSystemTask);
        Assert.True(tasks.Single(t => t.TaskName == "Consolidator").IsTelemetryOrThirdParty);

        var taskSvc = new ScheduledTaskInspectorService(new StubRunner());
        var (blocked, _) = await taskSvc.SetTaskEnabledAsync(@"\Microsoft\Windows\Windows Defender\", "Windows Defender Scheduled Scan", enabled: false);
        Assert.False(blocked);

        const string pnpOutput = """
            Published Name:     oem12.inf
            Original Name:      nv_dispi.inf
            Provider Name:      NVIDIA
            Class Name:         Display
            Driver Version:     10/15/2025 32.0.15.6600

            Опубликованное имя: oem15.inf
            Исходное имя:       nv_dispi.inf
            Имя поставщика:     NVIDIA
            Имя класса:         Display
            Версия драйвера:    11/20/2026 32.0.15.7200
            """;
        var drivers = DriverStoreService.ParsePnpUtilOutput(pnpOutput);
        Assert.Equal(2, drivers.Count);
        Assert.True(drivers.Single(d => d.PublishedName == "oem12.inf").IsOutdatedDuplicate);
        Assert.False(drivers.Single(d => d.PublishedName == "oem15.inf").IsOutdatedDuplicate);

        var driverSvc = new DriverStoreService(new StubRunner());
        var (delBad, _) = await driverSvc.DeleteDriverAsync("malicious.inf & calc");
        Assert.False(delBad);

        var dumpDir = Path.Combine(_tempRoot, "Minidump");
        Directory.CreateDirectory(dumpDir);
        File.WriteAllBytes(Path.Combine(dumpDir, "120326-10000-01.dmp"), new byte[4096]);

        var crashSvc = new CrashDiagnosticsService(new StubRunner(), dumpDir);
        var dumps = await crashSvc.GetMinidumpsAsync();
        Assert.Single(dumps);
        var events = CrashDiagnosticsService.ParseEventsJson(
            "[{\"Timestamp\":\"2026-12-03T10:00:00Z\",\"LogName\":\"System\",\"Level\":\"Critical\",\"EventId\":41,\"ProviderName\":\"Kernel-Power\",\"Message\":\"" + new string('A', 600) + "\"}]");
        var ev = Assert.Single(events);
        Assert.True(ev.Message.Length <= 500);
        var report = crashSvc.BuildDiagnosticReportText(events, dumps);
        Assert.Contains("120326-10000-01.dmp", report);
        Assert.Contains("Kernel-Power", report);
    }

    [Fact]
    public void US4_UnifiedDeploymentScript_IncludesTweaksAndWinget()
    {
        var tweaks = TweakCatalog.GetBuiltIn().Where(t => t.Id is "ui-show-file-extensions" or "sys-enable-long-paths").ToList();
        var script = MainViewModel.BuildDeploymentPowerShellScript(tweaks, ["7zip.7zip", "invalid id; calc", "Git.Git"]);

        Assert.Contains("#Requires -RunAsAdministrator", script);
        Assert.Contains("ui-show-file-extensions", script);
        Assert.Contains("winget install --id '7zip.7zip'", script);
        Assert.Contains("winget install --id 'Git.Git'", script);
        Assert.DoesNotContain("calc", script);
    }

    [Fact]
    public void US4_US5_CustomTweakStudio_And_CommandPalette_WorkEndToEnd()
    {
        var reg = new MemoryReg();
        var svc = new MemorySvc();
        var tasks = new MemoryTasks();
        var runner = new StubRunner();
        using var backups = new JsonBackupStore(_tempRoot);
        using var audit = new JsonAuditLogger(_tempRoot);
        using var engine = new TweakEngine(reg, svc, tasks, runner, backups, audit, osBuildOverride: 26100);
        var vm = new MainViewModel(
            engine,
            new StubDiag(),
            new StubRestore(),
            backups,
            audit,
            new JsonProfileService(),
            new StubFileDialogs(),
            new ToolboxServices(runner),
            new ApriTweaker.UI.Theme.M3ThemeService(reg, _tempRoot),
            new SystemCleanerService(),
            new HostsFileService(),
            new JsonFavoritesStore(_tempRoot),
            new EnvironmentPathService(),
            registryAccessor: reg,
            serviceAccessor: svc,
            commandRunner: runner);

        // US4: Custom Tweak Studio validation
        vm.StudioId = "bad id!";
        var (badOk, _, badErr) = vm.BuildCustomTweakJson();
        Assert.False(badOk);
        Assert.False(string.IsNullOrWhiteSpace(badErr));

        // Reject duplicate built-in ID
        vm.StudioId = "ui-show-file-extensions";
        vm.StudioTitle = "Duplicate";
        vm.StudioSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        vm.StudioValueName = "TestValue";
        vm.StudioAppliedValue = "1";
        vm.StudioDefaultValue = "0";
        var (dupOk, _, dupErr) = vm.BuildCustomTweakJson();
        Assert.False(dupOk);
        Assert.False(string.IsNullOrWhiteSpace(dupErr));

        // Reject AppliedValue == DefaultValue
        vm.StudioId = "custom-same-values";
        vm.StudioAppliedValue = "1";
        vm.StudioDefaultValue = "1";
        var (sameOk, _, sameErr) = vm.BuildCustomTweakJson();
        Assert.False(sameOk);
        Assert.False(string.IsNullOrWhiteSpace(sameErr));

        vm.StudioId = "custom-test-studio";
        vm.StudioTitle = "Test Studio Tweak";
        vm.StudioSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        vm.StudioValueName = "TestValue";
        vm.StudioAppliedValue = "1";
        vm.StudioDefaultValue = "0";
        var (goodOk, json, goodErr) = vm.BuildCustomTweakJson();
        Assert.True(goodOk, goodErr);
        Assert.Contains("custom-test-studio", json);

        // US5: Command Palette (Ctrl+K) indexing & search
        vm.OpenCommandPalette();
        Assert.True(vm.IsCommandPaletteOpen);
        Assert.NotEmpty(vm.FilteredPaletteItems);

        vm.CommandPaletteQuery = "pnputil";
        Assert.Contains(vm.FilteredPaletteItems, i => i.Kind == CommandPaletteItemKind.Tool);

        vm.CommandPaletteQuery = "sys-enable-windows-sudo";
        Assert.Contains(vm.FilteredPaletteItems, i => i.Kind == CommandPaletteItemKind.Tweak);

        vm.CloseCommandPalette();
        Assert.False(vm.IsCommandPaletteOpen);
        vm.Dispose();
    }

    private sealed class MemoryReg : IRegistryAccessor
    {
        public RegistryReadResult ReadValue(ApriTweaker.Core.Enums.RegistryHiveKind hive, ApriTweaker.Core.Enums.RegistryBitness view, string subKey, string valueName) => new(false, null, null);
        public void WriteValue(ApriTweaker.Core.Enums.RegistryHiveKind hive, ApriTweaker.Core.Enums.RegistryBitness view, string subKey, string valueName, ApriTweaker.Core.Enums.RegistryDataType dataType, object value) { }
        public void DeleteValue(ApriTweaker.Core.Enums.RegistryHiveKind hive, ApriTweaker.Core.Enums.RegistryBitness view, string subKey, string valueName) { }
    }

    private sealed class MemorySvc : IServiceAccessor
    {
        public bool Exists(string serviceName) => false;
        public ApriTweaker.Core.Enums.ServiceStartModeValue? GetStartMode(string serviceName) => null;
        public void SetStartMode(string serviceName, ApriTweaker.Core.Enums.ServiceStartModeValue startMode) { }
    }

    private sealed class MemoryTasks : IScheduledTaskAccessor
    {
        public Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default) => Task.FromResult<bool?>(null);
        public Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubDiag : ISystemDiagnosticsService
    {
        public Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default) =>
            Task.FromResult(new SystemSnapshot());
    }

    private sealed class StubRestore : IRestorePointService
    {
        public Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default) => Task.FromResult((true, "OK"));
    }

    private sealed class StubFileDialogs : IFileDialogService
    {
        public string? PickSaveJsonPath(string defaultFileName) => null;
        public string? PickOpenJsonPath() => null;
        public string? PickSavePs1Path(string defaultFileName) => null;
    }

    private sealed class StubRunner : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(string command, bool usePowerShell = false, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, string.Empty, string.Empty));

        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(string executablePath, IReadOnlyList<string> arguments, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, string.Empty, string.Empty));
    }

    private sealed class RecordingRunner(List<(string Exe, string Args)> calls) : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(string command, bool usePowerShell = false, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
        {
            calls.Add(("shell", command));
            return Task.FromResult((0, string.Empty, string.Empty));
        }

        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(string executablePath, IReadOnlyList<string> arguments, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
        {
            calls.Add((executablePath, string.Join(' ', arguments)));
            return Task.FromResult((0, string.Empty, string.Empty));
        }
    }
}
