using System.IO;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;

namespace ApriTweaker.Tests;

[Collection("AppState")]
public sealed class FullSafetyAuditTests : IDisposable
{
    private readonly string _tempRoot;

    public FullSafetyAuditTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ApriTweakerAuditTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Catalog_AllTweaks_HaveValidUniqueIds_Operations_And_DataTypes()
    {
        var tweaks = TweakCatalog.GetBuiltIn();
        Assert.Equal(200, tweaks.Count);

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tweaks)
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Id));
            Assert.True(ids.Add(t.Id), $"Duplicate tweak ID: {t.Id}");
            Assert.False(string.IsNullOrWhiteSpace(t.Title));
            Assert.False(string.IsNullOrWhiteSpace(t.Description));
            Assert.False(string.IsNullOrWhiteSpace(t.Subcategory));
            Assert.NotEmpty(t.Operations);
            Assert.True(t.MinWindowsBuild >= 19041, $"{t.Id} has MinWindowsBuild < 19041");

            foreach (var op in t.Operations)
            {
                switch (op)
                {
                    case RegistryOperation reg:
                        Assert.False(string.IsNullOrWhiteSpace(reg.SubKey), $"{t.Id} has empty SubKey");
                        Assert.NotNull(reg.AppliedValue);
                        if (reg.ValueType is RegistryDataType.DWord)
                        {
                            Assert.True(int.TryParse(reg.AppliedValue.ToString(), out _), $"{t.Id} DWord AppliedValue invalid");
                        }
                        break;
                    case ServiceOperation svc:
                        Assert.False(string.IsNullOrWhiteSpace(svc.ServiceName));
                        break;
                    case ScheduledTaskOperation task:
                        Assert.False(string.IsNullOrWhiteSpace(task.TaskPath));
                        Assert.False(string.IsNullOrWhiteSpace(task.TaskName));
                        break;
                    case CommandOperation cmd:
                        Assert.False(string.IsNullOrWhiteSpace(cmd.ApplyCommand));
                        break;
                }
            }
        }
    }

    [Fact]
    public void Catalog_AllPresets_AreConsistent_And_SafePresetContainsOnlySafeTweaks()
    {
        var byId = TweakCatalog.GetBuiltIn().ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        var presets = TweakCatalog.GetPresets("ru");
        var presetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var preset in presets)
        {
            Assert.True(presetIds.Add(preset.Id), $"Duplicate preset ID: {preset.Id}");
            Assert.NotEmpty(preset.TweakIds);
            foreach (var id in preset.TweakIds)
            {
                Assert.True(byId.TryGetValue(id, out var def), $"Preset {preset.Id} references unknown tweak {id}");
                if (preset.Id == "preset-clean-safe")
                {
                    Assert.Equal(TweakRiskLevel.Safe, def.RiskLevel);
                }
            }
        }

        var gaming = presets.Single(p => p.Id == "preset-gaming-latency");
        Assert.DoesNotContain("sys-disable-driver-updates-wu", gaming.TweakIds);
        Assert.DoesNotContain("svc-disable-sysmain", gaming.TweakIds);
        Assert.DoesNotContain("perf-disable-usb-selective-suspend", gaming.TweakIds);
    }

    [Fact]
    public void AuditRegressions_RealTimeIsUniversal_InvertedDefaults_And_Paths()
    {
        var byId = TweakCatalog.GetBuiltIn().ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

        var utc = byId["sys-enable-utc-bios-time"];
        Assert.NotEqual(TweakRiskLevel.Safe, utc.RiskLevel);
        Assert.True(utc.RequiresRestart);
        Assert.Contains("Dual-Boot", utc.Details ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        var rdp = byId["sec-disable-rdp"];
        Assert.Null(Assert.IsType<RegistryOperation>(rdp.Operations[0]).DefaultValue);
        Assert.Equal(TweakRiskLevel.Moderate, rdp.RiskLevel);

        var trim = byId["sys-enable-ssd-trim"];
        Assert.Null(Assert.IsType<RegistryOperation>(trim.Operations[0]).DefaultValue);

        var gameMode = byId["perf-enable-game-mode"];
        Assert.Null(Assert.IsType<RegistryOperation>(gameMode.Operations[0]).DefaultValue);

        var statusBar = byId["ui-explorer-status-bar"];
        Assert.Null(Assert.IsType<RegistryOperation>(statusBar.Operations[0]).DefaultValue);

        var hide3d = byId["ui-explorer-hide-3d-objects"];
        Assert.Equal(19045, hide3d.MaxWindowsBuild);

        var zoneInfo = byId["privacy-disable-save-zone-info"];
        Assert.Equal(TweakRiskLevel.Advanced, zoneInfo.RiskLevel);

        var clickToDo = byId["ai-disable-click-to-do"];
        Assert.Equal(@"Software\Microsoft\Windows\Shell\ClickToDo", Assert.IsType<RegistryOperation>(clickToDo.Operations[0]).SubKey);

        var phoneLink = byId["debloat-disable-phone-link-start"];
        var phoneReg = Assert.IsType<RegistryOperation>(phoneLink.Operations[0]);
        Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe", phoneReg.SubKey);
        Assert.Equal("IsEnabled", phoneReg.ValueName);

        Assert.False(byId.ContainsKey("ui-taskbar-combine-when-full"));
    }

    [Fact]
    public void ConflictDetector_IdentifiesKnownConflicts_And_NoTaskbarGlomDuplicate()
    {
        var conflicts = TweakConflictDetector.FindConflicts(TweakCatalog.GetBuiltIn());

        Assert.Contains(conflicts, c =>
            (c.FirstTweakId == "privacy-disable-explorer-search-history" && c.SecondTweakId == "debloat-disable-start-webview2")
            || (c.FirstTweakId == "debloat-disable-start-webview2" && c.SecondTweakId == "privacy-disable-explorer-search-history"));

        Assert.Contains(conflicts, c =>
            (c.FirstTweakId == "perf-disable-hibernation" && c.SecondTweakId == "perf-disable-fast-startup")
            || (c.FirstTweakId == "perf-disable-fast-startup" && c.SecondTweakId == "perf-disable-hibernation"));

        Assert.DoesNotContain(conflicts, c =>
            c.FirstTweakId == "ui-taskbar-combine-when-full" || c.SecondTweakId == "ui-taskbar-combine-when-full");
    }

    [Fact]
    public async Task TweakEngine_PartialFailure_RollsBackFirstOperation_And_CleansNewBackup()
    {
        var registry = new FaultyRegistryAccessor(failOnWriteIndex: 2);
        var services = new MemoryServiceAccessor();
        var tasks = new MemoryTaskAccessor();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        using var engine = new TweakEngine(registry, services, tasks, new DummyCommandRunner(), backups, audit, osBuildOverride: 26100);

        var multiOp = new TweakDefinition
        {
            Id = "test-multi-op-rollback",
            Title = "Multi Op",
            Description = "Multi Op",
            Category = TweakCategory.System,
            Subcategory = "Test",
            RiskLevel = TweakRiskLevel.Safe,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "Val1", RegistryDataType.DWord, 1, 0),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Test", "Val2", RegistryDataType.DWord, 1, 0)
            ]
        };

        registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "Val1", RegistryDataType.DWord, 99);

        var result = await engine.ApplyAsync(multiOp);

        Assert.False(result.Success);
        Assert.Equal(TweakState.Error, result.ResultingState);
        Assert.False(result.BackupCreated);

        var restored = registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "Val1");
        Assert.True(restored.Exists);
        Assert.Equal(99, Convert.ToInt32(restored.Value));
        Assert.Null(await backups.GetBackupAsync(multiOp.Id));
    }

    [Fact]
    public async Task TweakEngine_ReapplyDoesNotOverwriteOriginalBaseline_And_InvalidChoiceIsRejected()
    {
        var registry = new FaultyRegistryAccessor();
        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        using var engine = new TweakEngine(registry, new MemoryServiceAccessor(), new MemoryTaskAccessor(), new DummyCommandRunner(), backups, audit, osBuildOverride: 26100);

        var tweak = TweakCatalog.GetBuiltIn().First(t => t.Id == "ui-taskbar-never-combine");
        registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarGlomLevel", RegistryDataType.DWord, 0);

        var first = await engine.ApplyWithValueAsync(tweak, 2);
        Assert.True(first.Success);
        Assert.True(first.BackupCreated);

        var second = await engine.ApplyWithValueAsync(tweak, 1);
        Assert.True(second.Success);
        Assert.False(second.BackupCreated);

        var invalid = await engine.ApplyWithValueAsync(tweak, 999);
        Assert.False(invalid.Success);

        var reverted = await engine.RevertAsync(tweak);
        Assert.True(reverted.Success);
        var read = registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarGlomLevel");
        Assert.Equal(0, Convert.ToInt32(read.Value));
    }

    [Fact]
    public async Task TweakEngine_ServiceAndTask_ApplyAndRevert_And_CliPresetFiltersByOsBuild()
    {
        var registry = new FaultyRegistryAccessor();
        var services = new MemoryServiceAccessor();
        services.SetStartMode("DiagTrack", ServiceStartModeValue.Automatic);
        var tasks = new MemoryTaskAccessor();
        await tasks.SetTaskEnabledAsync(@"\Microsoft\Windows\Customer Experience Improvement Program\", "Consolidator", true);
        await tasks.SetTaskEnabledAsync(@"\Microsoft\Windows\Customer Experience Improvement Program\", "UsbCeip", true);

        var backups = new JsonBackupStore(_tempRoot);
        var audit = new JsonAuditLogger(_tempRoot);
        using var engine = new TweakEngine(registry, services, tasks, new DummyCommandRunner(), backups, audit, osBuildOverride: 19045);

        var svcTweak = TweakCatalog.GetBuiltIn().First(t => t.Id == "svc-disable-diagtrack");
        var taskTweak = TweakCatalog.GetBuiltIn().First(t => t.Id == "task-disable-ceip-consolidator");

        Assert.True((await engine.ApplyAsync(svcTweak)).Success);
        Assert.Equal(ServiceStartModeValue.Disabled, services.GetStartMode("DiagTrack"));
        Assert.True((await engine.RevertAsync(svcTweak)).Success);
        Assert.Equal(ServiceStartModeValue.Automatic, services.GetStartMode("DiagTrack"));

        Assert.True((await engine.ApplyAsync(taskTweak)).Success);
        Assert.False(await tasks.IsTaskEnabledAsync(@"\Microsoft\Windows\Customer Experience Improvement Program\", "Consolidator"));
        Assert.True((await engine.RevertAsync(taskTweak)).Success);
        Assert.True(await tasks.IsTaskEnabledAsync(@"\Microsoft\Windows\Customer Experience Improvement Program\", "Consolidator"));

        var cli = new CliRunner(engine, new JsonProfileService(), new DummyRestorePoint(), new DummyComponentRestart());
        using var sw = new StringWriter();
        var exitCode = await cli.RunAsync(new CliOptions { PresetId = "preset-clean-safe" }, sw);
        Assert.Equal(0, exitCode);
    }

    private sealed class FaultyRegistryAccessor(int failOnWriteIndex = -1) : IRegistryAccessor
    {
        private readonly Dictionary<string, (RegistryDataType Type, object Value)> _store = new(StringComparer.OrdinalIgnoreCase);
        private int _writeCount;

        private static string Key(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            $"{hive}|{view}|{subKey}|{valueName}";

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _store.TryGetValue(Key(hive, view, subKey, valueName), out var e)
                ? new RegistryReadResult(true, e.Type, e.Value)
                : new RegistryReadResult(false, null, null);

        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value)
        {
            _writeCount++;
            if (failOnWriteIndex > 0 && _writeCount == failOnWriteIndex)
            {
                throw new UnauthorizedAccessException("Simulated HKLM write failure");
            }
            _store[Key(hive, view, subKey, valueName)] = (dataType, value);
        }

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

    private sealed class DummyCommandRunner : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(string command, bool usePowerShell = false, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, string.Empty, string.Empty));
        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(string executablePath, IReadOnlyList<string> arguments, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, string.Empty, string.Empty));
    }

    private sealed class DummyRestorePoint : IRestorePointService
    {
        public Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default) =>
            Task.FromResult((true, "OK"));
    }

    private sealed class DummyComponentRestart : IComponentRestartService
    {
        public Task<IReadOnlyList<string>> RestartForTweaksAsync(IEnumerable<TweakDefinition> appliedTweaks, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);
    }
}
