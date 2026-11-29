using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;

namespace ApriTweaker.Tests;

public sealed class TweakEngineTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly InMemoryRegistryAccessor _registry = new();
    private readonly InMemoryServiceAccessor _services = new();
    private readonly InMemoryTaskAccessor _tasks = new();
    private readonly FakeCommandRunner _commands = new();
    private readonly JsonBackupStore _backups;
    private readonly JsonAuditLogger _audit;

    public TweakEngineTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ApriTweakerTests_" + Guid.NewGuid().ToString("N"));
        _backups = new JsonBackupStore(_tempRoot);
        _audit = new JsonAuditLogger(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAndRevert_MissingRegistryKey_DeletesKeyOnRevert()
    {
        var tweak = new TweakDefinition
        {
            Id = "test-missing-key",
            Title = "Test Missing Key",
            Description = "Desc",
            Category = TweakCategory.Privacy,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Safe,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "AllowTelemetry", RegistryDataType.DWord, 0, null)
            ]
        };

        var engine = CreateEngine();

        var initial = await engine.DetectStateAsync(tweak);
        Assert.Equal(TweakState.Default, initial.State);

        var applyResult = await engine.ApplyAsync(tweak);
        Assert.True(applyResult.Success);
        Assert.True(applyResult.BackupCreated);
        Assert.Equal(TweakState.Applied, applyResult.ResultingState);

        var backup = await _backups.GetBackupAsync(tweak.Id);
        Assert.NotNull(backup);
        Assert.Single(backup!.Entries);
        Assert.False(backup.Entries[0].Existed);

        var revertResult = await engine.RevertAsync(tweak);
        Assert.True(revertResult.Success);
        Assert.Equal(TweakState.Default, revertResult.ResultingState);
        Assert.False(_registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "AllowTelemetry").Exists);
        Assert.Null(await _backups.GetBackupAsync(tweak.Id));
    }

    [Fact]
    public async Task ApplyTwice_DoesNotOverwriteBaselineBackup()
    {
        _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "HideFileExt", RegistryDataType.DWord, 1);

        var tweak = new TweakDefinition
        {
            Id = "test-baseline-immutability",
            Title = "Show extensions",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "Explorer",
            RiskLevel = TweakRiskLevel.Safe,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "HideFileExt", RegistryDataType.DWord, 0, 1)
            ]
        };

        var engine = CreateEngine();

        var first = await engine.ApplyAsync(tweak);
        Assert.True(first.BackupCreated);

        var second = await engine.ApplyAsync(tweak);
        Assert.False(second.BackupCreated);

        var backup = await _backups.GetBackupAsync(tweak.Id);
        Assert.NotNull(backup);
        Assert.True(backup!.Entries[0].Existed);
        Assert.Equal("1", backup.Entries[0].SerializedValue);

        var revert = await engine.RevertAsync(tweak);
        Assert.Equal(TweakState.Default, revert.ResultingState);
        var restored = _registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "HideFileExt");
        Assert.Equal(1, Convert.ToInt32(restored.Value));
    }

    [Fact]
    public async Task DetectState_RespectsMinWindowsBuild()
    {
        var win11Tweak = new TweakDefinition
        {
            Id = "win11-only",
            Title = "Win11 Feature",
            Description = "Desc",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "AI",
            RiskLevel = TweakRiskLevel.Safe,
            MinWindowsBuild = 22621,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "Copilot", RegistryDataType.DWord, 1, null)
            ]
        };

        var win10Engine = CreateEngine(osBuild: 19045);
        var snapshot = await win10Engine.DetectStateAsync(win11Tweak);
        Assert.Equal(TweakState.Unsupported, snapshot.State);

        var apply = await win10Engine.ApplyAsync(win11Tweak);
        Assert.False(apply.Success);
        Assert.Equal(TweakState.Unsupported, apply.ResultingState);
    }

    [Fact]
    public async Task ServiceAndTask_ApplyAndRevertAllBackedUp_RestoresOriginalModes()
    {
        _services.SetInitial("DiagTrack", ServiceStartModeValue.Automatic);
        _tasks.SetInitial(@"\Microsoft\Windows\CEIP\", "Consolidator", enabled: true);

        var svcTweak = new TweakDefinition
        {
            Id = "svc-diag",
            Title = "Disable DiagTrack",
            Description = "Desc",
            Category = TweakCategory.Services,
            Subcategory = "Telemetry",
            RiskLevel = TweakRiskLevel.Moderate,
            Operations = [new ServiceOperation("DiagTrack", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)]
        };

        var taskTweak = new TweakDefinition
        {
            Id = "task-ceip",
            Title = "Disable CEIP",
            Description = "Desc",
            Category = TweakCategory.Services,
            Subcategory = "Tasks",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new ScheduledTaskOperation(@"\Microsoft\Windows\CEIP\", "Consolidator", DisableOnApply: true)]
        };

        var engine = CreateEngine();
        var applied = await engine.ApplyBatchAsync([svcTweak, taskTweak]);
        Assert.Equal(2, applied.Count);
        Assert.All(applied, r => Assert.True(r.Success));

        Assert.Equal(ServiceStartModeValue.Disabled, _services.GetStartMode("DiagTrack"));
        Assert.False(await _tasks.IsTaskEnabledAsync(@"\Microsoft\Windows\CEIP\", "Consolidator"));

        var reverts = await engine.RevertAllBackedUpAsync([svcTweak, taskTweak]);
        Assert.Equal(2, reverts.Count);
        Assert.All(reverts, r => Assert.True(r.Success));
        Assert.Equal(ServiceStartModeValue.Automatic, _services.GetStartMode("DiagTrack"));
        Assert.True(await _tasks.IsTaskEnabledAsync(@"\Microsoft\Windows\CEIP\", "Consolidator"));

        var auditEntries = await _audit.GetEntriesAsync();
        Assert.True(auditEntries.Count >= 4);
    }

    [Fact]
    public async Task ProfileExportAndImport_RoundTripsCorrectly()
    {
        var profileService = new JsonProfileService();
        var file = Path.Combine(_tempRoot, "profiles", "my-profile.json");

        var profile = new TweakProfile
        {
            Name = "Gaming Setup",
            Description = "Personal gaming tweaks",
            TweakIds = ["perf-enable-game-mode", "ui-classic-context-menu"]
        };

        await profileService.ExportAsync(file, profile);
        var loaded = await profileService.ImportAsync(file);

        Assert.Equal("Gaming Setup", loaded.Name);
        Assert.Equal("Personal gaming tweaks", loaded.Description);
        Assert.Equal(2, loaded.TweakIds.Count);
        Assert.Contains("perf-enable-game-mode", loaded.TweakIds);
        Assert.Contains("ui-classic-context-menu", loaded.TweakIds);
    }

    [Fact]
    public async Task Apply_WhenRegistryWriteDoesNotApply_ReturnsFailure()
    {
        var readOnlyEngine = new TweakEngine(
            new ReadOnlyRegistryAccessor(), _services, _tasks, _commands, _backups, _audit, 26100);

        var tweak = new TweakDefinition
        {
            Id = "test-readonly",
            Title = "Readonly Key",
            Description = "Desc",
            Category = TweakCategory.Privacy,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new RegistryOperation(RegistryHiveKind.LocalMachine, @"Software\Test", "Val", RegistryDataType.DWord, 1, 0)]
        };

        var result = await readOnlyEngine.ApplyAsync(tweak);
        Assert.False(result.Success);
        Assert.Equal(TweakState.Default, result.ResultingState);
    }

    [Fact]
    public async Task UnsignedDWord_And_CommandOnlyBackupCleanup_WorkCleanly()
    {
        _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Test", "Flags", RegistryDataType.DWord, unchecked((int)0xFFFFFFFF));

        var dwordTweak = new TweakDefinition
        {
            Id = "test-unsigned-dword",
            Title = "Unsigned DWORD",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "UI",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "Flags", RegistryDataType.DWord, 0, unchecked((uint)0xFFFFFFFF))]
        };

        var cmdTweak = new TweakDefinition
        {
            Id = "test-cmd-only",
            Title = "Cmd Only",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "Cmd",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new CommandOperation("echo apply", "echo revert")]
        };

        var engine = CreateEngine();
        Assert.Equal(TweakState.Default, (await engine.DetectStateAsync(dwordTweak)).State);
        Assert.True((await engine.ApplyAsync(dwordTweak)).Success);
        Assert.True((await engine.RevertAsync(dwordTweak)).Success);

        Assert.True((await engine.ApplyAsync(cmdTweak)).Success);
        Assert.NotNull(await _backups.GetBackupAsync(cmdTweak.Id));
        Assert.True((await engine.RevertAsync(cmdTweak)).Success);
        Assert.Null(await _backups.GetBackupAsync(cmdTweak.Id));
        Assert.Equal([("echo apply", true), ("echo revert", true)], _commands.Executed);
    }

    [Fact]
    public async Task RevertOrphanBackupAsync_RestoresRegistryAndRemovesBackup()
    {
        var orphan = new TweakBackupRecord
        {
            TweakId = "legacy-tweak",
            TweakTitle = "Legacy",
            CapturedAtUtc = DateTimeOffset.UtcNow,
            Entries =
            [
                new BackupEntry
                {
                    Kind = BackupEntryKind.Registry,
                    TargetKey = @"CurrentUser\Software\Legacy\Flag",
                    Existed = true,
                    ValueType = nameof(RegistryDataType.DWord),
                    SerializedValue = "42",
                    Hive = RegistryHiveKind.CurrentUser,
                    View = RegistryBitness.Registry64,
                    SubKey = @"Software\Legacy",
                    ValueName = "Flag"
                }
            ]
        };
        await _backups.SaveBaselineIfMissingAsync(orphan);

        var engine = CreateEngine();
        var res = await engine.RevertOrphanBackupAsync(orphan);

        Assert.True(res.Success);
        Assert.Equal(42, Convert.ToInt32(_registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Legacy", "Flag").Value));
        Assert.Null(await _backups.GetBackupAsync("legacy-tweak"));
    }

    [Fact]
    public async Task DesiredStateStore_TracksApplyAndRevert_AndPersists()
    {
        var desiredStore = new JsonDesiredStateStore(_tempRoot);
        var tweak = new TweakDefinition
        {
            Id = "desired-state-test",
            Title = "Desired Test",
            Description = "Desc",
            Category = TweakCategory.Privacy,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Safe,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Desired", "Enabled", RegistryDataType.DWord, 1, 0)
            ]
        };

        var engine = new TweakEngine(_registry, _services, _tasks, _commands, _backups, _audit, 26100, desiredStore);
        var applyRes = await engine.ApplyAsync(tweak);
        Assert.True(applyRes.Success);

        var reloaded = new JsonDesiredStateStore(_tempRoot);
        var desiredAfterApply = await reloaded.GetDesiredIdsAsync();
        Assert.Contains("desired-state-test", desiredAfterApply);

        var revertRes = await engine.RevertAsync(tweak);
        Assert.True(revertRes.Success);
        var desiredAfterRevert = await reloaded.GetDesiredIdsAsync();
        Assert.DoesNotContain("desired-state-test", desiredAfterRevert);
    }

    [Fact]
    public async Task ApplyWithValueAsync_CapturesBaselineAndRevertsParametricTweakCleanly()
    {
        _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Param", "Glom", RegistryDataType.DWord, 0);
        var tweak = new TweakDefinition
        {
            Id = "param-glom-test",
            Title = "Taskbar Grouping",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "Taskbar",
            RiskLevel = TweakRiskLevel.Safe,
            Choices =
            [
                new TweakChoiceOption(2, "Никогда", "Never"),
                new TweakChoiceOption(1, "При заполнении", "When Full"),
                new TweakChoiceOption(0, "Всегда", "Always")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Param", "Glom", RegistryDataType.DWord, 2, 0)
            ]
        };

        var engine = CreateEngine();
        var res = await engine.ApplyWithValueAsync(tweak, 1);
        Assert.True(res.Success);
        Assert.True(res.BackupCreated);
        Assert.Equal(1, Convert.ToInt32(await engine.ReadPrimaryValueAsync(tweak)));

        var revertRes = await engine.RevertAsync(tweak);
        Assert.True(revertRes.Success);
        Assert.Equal(0, Convert.ToInt32(await engine.ReadPrimaryValueAsync(tweak)));
    }

    [Fact]
    public async Task ApplyAsTrustedInstallerAsync_EnforcesExpertAndDefenderGuards_AndExecutesValidExpert()
    {
        var runner = new SpyTrustedInstallerRunner((cmd, _) =>
        {
            _registry.WriteValue(
                RegistryHiveKind.LocalMachine,
                RegistryBitness.Registry64,
                @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
                "Enabled",
                RegistryDataType.DWord,
                0);
            return (0, "OK", string.Empty);
        });
        var desired = new JsonDesiredStateStore(_tempRoot);
        var engine = new TweakEngine(_registry, _services, _tasks, _commands, _backups, _audit, 26100, desired, runner);

        var safeTweak = new TweakDefinition
        {
            Id = "safe-tweak",
            Title = "Safe",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "UI",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Test", "Val", RegistryDataType.DWord, 1, 0)]
        };
        var safeResult = await engine.ApplyAsTrustedInstallerAsync(safeTweak);
        Assert.False(safeResult.Success);
        Assert.Empty(runner.ExecutedCommands);

        var defenderTweak = new TweakDefinition
        {
            Id = "blocked-defender",
            Title = "Defender",
            Description = "Desc",
            Category = TweakCategory.Security,
            Subcategory = "Sec",
            RiskLevel = TweakRiskLevel.Expert,
            Operations = [new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Defender\Features", "TamperProtection", RegistryDataType.DWord, 0, 5)]
        };
        var defenderResult = await engine.ApplyAsTrustedInstallerAsync(defenderTweak);
        Assert.False(defenderResult.Success);
        Assert.Empty(runner.ExecutedCommands);

        _registry.WriteValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
            "Enabled",
            RegistryDataType.DWord,
            1);

        var expertTweak = new TweakDefinition
        {
            Id = "perf-disable-vbs-memory-integrity",
            Title = "HVCI",
            Description = "Desc",
            Category = TweakCategory.Performance,
            Subcategory = "Gaming",
            RiskLevel = TweakRiskLevel.Expert,
            Operations = [new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", RegistryDataType.DWord, 0, 1)]
        };

        var expertResult = await engine.ApplyAsTrustedInstallerAsync(expertTweak);
        Assert.True(expertResult.Success);
        Assert.True(expertResult.BackupCreated);
        var tiCmd = Assert.Single(runner.ExecutedCommands);
        Assert.Contains("HypervisorEnforcedCodeIntegrity", tiCmd);
        var entries = await _audit.GetEntriesAsync();
        Assert.Contains(entries, e => e.TweakId == "perf-disable-vbs-memory-integrity" && e.Message.Contains("[TrustedInstaller]"));
    }

    [Fact]
    public async Task RevertAsync_WhenRegistryIsReadOnly_ReturnsFailureAndKeepsBackup()
    {
        var readOnlyReg = new ReadOnlyRegistryAccessor();
        readOnlyReg.SetValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"Software\Test", "Val", RegistryDataType.DWord, 1);

        var tweak = new TweakDefinition
        {
            Id = "failed-revert-test",
            Title = "Failed Revert",
            Description = "Desc",
            Category = TweakCategory.Privacy,
            Subcategory = "Sub",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new RegistryOperation(RegistryHiveKind.LocalMachine, @"Software\Test", "Val", RegistryDataType.DWord, 1, 0)]
        };

        await _backups.SaveBaselineIfMissingAsync(new TweakBackupRecord
        {
            TweakId = tweak.Id,
            TweakTitle = tweak.Title,
            Entries =
            [
                new BackupEntry
                {
                    Kind = BackupEntryKind.Registry,
                    Hive = RegistryHiveKind.LocalMachine,
                    View = RegistryBitness.Registry64,
                    SubKey = @"Software\Test",
                    ValueName = "Val",
                    Existed = true,
                    ValueType = "DWord",
                    SerializedValue = "0"
                }
            ]
        });

        var engine = new TweakEngine(readOnlyReg, _services, _tasks, _commands, _backups, _audit, 26100);
        var revertRes = await engine.RevertAsync(tweak);

        Assert.False(revertRes.Success);
        Assert.Equal(TweakState.Applied, revertRes.ResultingState);
        Assert.NotNull(await _backups.GetBackupAsync(tweak.Id));
    }

    [Fact]
    public async Task ApplyWithValueAsync_RejectsUnlistedChoiceAndNoChoiceTweak()
    {
        var choiceTweak = new TweakDefinition
        {
            Id = "param-validation-test",
            Title = "Param Validation",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "UI",
            RiskLevel = TweakRiskLevel.Safe,
            Choices =
            [
                new TweakChoiceOption(0, "Выкл", "Off"),
                new TweakChoiceOption(1, "Вкл", "On")
            ],
            Operations = [new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\ParamVal", "Mode", RegistryDataType.DWord, 1, 0)]
        };
        var plainTweak = choiceTweak with { Id = "plain-no-choice-test", Choices = [] };

        var engine = CreateEngine();
        var invalidChoice = await engine.ApplyWithValueAsync(choiceTweak, 999);
        Assert.False(invalidChoice.Success);

        var noChoice = await engine.ApplyWithValueAsync(plainTweak, 1);
        Assert.False(noChoice.Success);
    }

    [Fact]
    public async Task TypeMismatch_MultiStringBackup_AndBackupStoreCollisions_AreHandledSafely()
    {
        _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\TypeTest", "DwVal", RegistryDataType.String, "not-a-number");
        var mismatchTweak = new TweakDefinition
        {
            Id = "type-mismatch-test",
            Title = "Type Mismatch",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "Test",
            RiskLevel = TweakRiskLevel.Safe,
            Operations = [new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\TypeTest", "DwVal", RegistryDataType.DWord, 1, 0)]
        };

        var engine = CreateEngine();
        var state = await engine.DetectStateAsync(mismatchTweak);
        Assert.Equal(TweakState.Custom, state.State);

        _registry.WriteValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SYSTEM\MultiTest", "Items", RegistryDataType.MultiString, new[] { "Line1", "Line2" });
        var multiTweak = new TweakDefinition
        {
            Id = "multi-string-test",
            Title = "MultiString",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "Test",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Operations = [new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\MultiTest", "Items", RegistryDataType.MultiString, new[] { "Changed" }, new[] { "Line1", "Line2" })]
        };

        var applyRes = await engine.ApplyAsync(multiTweak);
        Assert.True(applyRes.Success);
        var revRes = await engine.RevertAsync(multiTweak);
        Assert.True(revRes.Success);
        var restored = _registry.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, @"SYSTEM\MultiTest", "Items").Value as string[];
        Assert.Equal(new[] { "Line1", "Line2" }, restored);

        await _backups.SaveBaselineIfMissingAsync(new TweakBackupRecord { TweakId = "a.b", TweakTitle = "Dot" });
        await _backups.SaveBaselineIfMissingAsync(new TweakBackupRecord { TweakId = "a/b", TweakTitle = "Slash" });
        Assert.Equal("Dot", (await _backups.GetBackupAsync("a.b"))?.TweakTitle);
        Assert.Equal("Slash", (await _backups.GetBackupAsync("a/b"))?.TweakTitle);
    }

    private sealed class SpyTrustedInstallerRunner(Func<string, bool, (int ExitCode, string StdOut, string StdErr)> handler) : ITrustedInstallerRunner
    {
        public bool IsAvailable => true;
        public List<string> ExecutedCommands { get; } = [];

        public Task<(int ExitCode, string StdOut, string StdErr)> RunCommandAsync(
            string command,
            bool usePowerShell = true,
            CancellationToken ct = default)
        {
            ExecutedCommands.Add(command);
            return Task.FromResult(handler(command, usePowerShell));
        }
    }

    private TweakEngine CreateEngine(int osBuild = 26100) =>
        new(_registry, _services, _tasks, _commands, _backups, _audit, osBuild);

    private sealed class InMemoryRegistryAccessor : IRegistryAccessor
    {
        private readonly Dictionary<string, (RegistryDataType Type, object Value)> _store = new(StringComparer.OrdinalIgnoreCase);

        private static string Key(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            $"{hive}|{view}|{subKey}|{valueName}";

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName)
        {
            return _store.TryGetValue(Key(hive, view, subKey, valueName), out var entry)
                ? new RegistryReadResult(true, entry.Type, entry.Value)
                : new RegistryReadResult(false, null, null);
        }

        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value)
        {
            _store[Key(hive, view, subKey, valueName)] = (dataType, value);
        }

        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName)
        {
            _store.Remove(Key(hive, view, subKey, valueName));
        }
    }

    private sealed class InMemoryServiceAccessor : IServiceAccessor
    {
        private readonly Dictionary<string, ServiceStartModeValue> _modes = new(StringComparer.OrdinalIgnoreCase);

        public void SetInitial(string name, ServiceStartModeValue mode) => _modes[name] = mode;
        public bool Exists(string serviceName) => _modes.ContainsKey(serviceName);
        public ServiceStartModeValue? GetStartMode(string serviceName) =>
            _modes.TryGetValue(serviceName, out var mode) ? mode : null;
        public void SetStartMode(string serviceName, ServiceStartModeValue startMode) => _modes[serviceName] = startMode;
    }

    private sealed class InMemoryTaskAccessor : IScheduledTaskAccessor
    {
        private readonly Dictionary<string, bool> _tasks = new(StringComparer.OrdinalIgnoreCase);

        public void SetInitial(string path, string name, bool enabled) => _tasks[$"{path}|{name}"] = enabled;

        public Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default)
        {
            return Task.FromResult(_tasks.TryGetValue($"{taskPath}|{taskName}", out var enabled) ? (bool?)enabled : null);
        }

        public Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
        {
            _tasks[$"{taskPath}|{taskName}"] = enabled;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCommandRunner : ICommandRunner
    {
        public List<(string Command, bool UsePowerShell)> Executed { get; } = [];

        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
            string command,
            bool usePowerShell = true,
            Action<CommandOutputLine>? onOutput = null,
            CancellationToken ct = default)
        {
            Executed.Add((command, usePowerShell));
            return Task.FromResult((0, string.Empty, string.Empty));
        }
    }

    private sealed class ReadOnlyRegistryAccessor : IRegistryAccessor
    {
        private readonly Dictionary<string, (RegistryDataType Type, object Value)> _readStore = new(StringComparer.OrdinalIgnoreCase);

        public void SetValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType type, object value) =>
            _readStore[$"{hive}|{view}|{subKey}|{valueName}"] = (type, value);

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _readStore.TryGetValue($"{hive}|{view}|{subKey}|{valueName}", out var entry)
                ? new RegistryReadResult(true, entry.Type, entry.Value)
                : new RegistryReadResult(false, null, null);
        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) { }
        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) { }
    }

    [Fact]
    public void PowerShellHelper_DefaultValueNameAndServiceAndCmd_GenerateSafeCheckedScript()
    {
        var tweak = new TweakDefinition
        {
            Id = "ps-script-check",
            Title = "PS Script Check",
            Description = "Desc",
            Category = TweakCategory.Interface,
            Subcategory = "Context Menu",
            RiskLevel = TweakRiskLevel.Moderate,
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", RegistryDataType.String, "", null),
                new ServiceOperation("DiagTrack", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic),
                new CommandOperation("echo ok", "echo revert", null, null, UsePowerShell: false)
            ]
        };

        var ps = PowerShellHelper.BuildScriptForTweak(tweak, isRollback: false);
        var expected = string.Join(Environment.NewLine,
        [
            "$ErrorActionPreference = 'Stop'",
            "# --- PS Script Check [ps-script-check] ---",
            "$__base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryView]::Registry64)",
            "$__key = $null",
            "try {",
            @"    $__key = $__base.CreateSubKey('Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32', $true)",
            @"    if ($null -eq $__key) { throw 'Failed to open or create registry subkey: Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32' }",
            "    $__key.SetValue('', '', [Microsoft.Win32.RegistryValueKind]::String)",
            "} finally {",
            "    if ($null -ne $__key) { $__key.Dispose() }",
            "    $__base.Dispose()",
            "}",
            "if (Get-Service -Name 'DiagTrack' -ErrorAction SilentlyContinue) {",
            "    sc.exe config 'DiagTrack' start= disabled | Out-Null",
            "    if ($LASTEXITCODE -ne 0) { throw \"sc.exe config failed with exit code $LASTEXITCODE\" }",
            "    Stop-Service -Name 'DiagTrack' -Force -ErrorAction SilentlyContinue",
            "}",
            "$__cmd = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String('ZWNobyBvaw=='))",
            "$__cmdExe = [System.IO.Path]::Combine([Environment]::GetFolderPath([Environment+SpecialFolder]::System), 'cmd.exe')",
            "$__psi = New-Object System.Diagnostics.ProcessStartInfo $__cmdExe, ('/d /c ' + $__cmd)",
            "$__psi.UseShellExecute = $false",
            "$__p = [System.Diagnostics.Process]::Start($__psi)",
            "try {",
            "    $__p.WaitForExit()",
            "    $__code = $__p.ExitCode",
            "} finally {",
            "    if ($null -ne $__p) { $__p.Dispose() }",
            "}",
            "if ($__code -ne 0) { throw \"CMD command failed with exit code $__code\" }",
            "",
            ""
        ]);
        Assert.Equal(expected, ps);
    }

    [Fact]
    public async Task TweakEngine_MultiStringAndMixedUnknownCommand_DetectAndApplyCleanly()
    {
        var tweak = new TweakDefinition
        {
            Id = "mixed-multi-apply",
            Title = "Mixed MultiString + Opaque Cmd",
            Description = "Desc",
            Category = TweakCategory.System,
            Subcategory = "Test",
            RiskLevel = TweakRiskLevel.Moderate,
            Operations =
            [
                new RegistryOperation(
                    RegistryHiveKind.LocalMachine,
                    @"SYSTEM\Test",
                    "PendingRename",
                    RegistryDataType.MultiString,
                    new[] { "line1", "line2" },
                    null),
                new CommandOperation("echo applied", "echo reverted", null, null, UsePowerShell: false)
            ]
        };

        var engine = CreateEngine();
        Assert.Equal(TweakState.Default, (await engine.DetectStateAsync(tweak)).State);

        var applied = await engine.ApplyAsync(tweak);
        Assert.True(applied.Success);
        Assert.Equal(TweakState.Applied, applied.ResultingState);
        Assert.Equal([("echo applied", false)], _commands.Executed);
    }

    [Fact]
    public async Task JsonBackupStore_CorruptJson_QuarantinesFileAndReturnsNull()
    {
        var backupsDir = Path.Combine(_tempRoot, "Backups");
        Directory.CreateDirectory(backupsDir);

        var sample = new TweakBackupRecord { TweakId = "corrupt-test", TweakTitle = "Corrupt" };
        await _backups.SaveBaselineIfMissingAsync(sample);

        var files = Directory.GetFiles(backupsDir, "*.json");
        var jsonFile = Assert.Single(files);
        await File.WriteAllTextAsync(jsonFile, "{ broken json");

        var loaded = await _backups.GetBackupAsync("corrupt-test");
        Assert.Null(loaded);
        Assert.False(File.Exists(jsonFile));
        Assert.NotEmpty(Directory.GetFiles(backupsDir, "*.corrupt.*.bak"));
    }
}
