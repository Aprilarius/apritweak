using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.ViewModels;

namespace ApriTweaker.Tests;

public sealed class RoadmapV41Tests
{
    [Fact]
    public void US1_TweakItemViewModel_PopulatesRichHoverDetailsAndTargets()
    {
        var def = TweakCatalog.GetBuiltIn().First(t => t.Id == "privacy-consent-deny-camera");
        var vm = new TweakItemViewModel(def, (_, _) => Task.CompletedTask, _ => Task.CompletedTask);

        Assert.True(vm.HasDetails);
        Assert.False(string.IsNullOrWhiteSpace(vm.DetailsText));
        Assert.False(string.IsNullOrWhiteSpace(vm.HoverRiskExplanation));
        Assert.False(string.IsNullOrWhiteSpace(vm.HoverImpactSummary));
        Assert.Contains("ConsentStore\\webcam", vm.HoverTargetsText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void US2_AllNewV41Tweaks_HaveEnglishLocalization_And_StoreFiltering()
    {
        var builtIn = TweakCatalog.GetBuiltIn();
        var ids = builtIn.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains("ai-disable-gaming-copilot", ids);
        Assert.Contains("privacy-consent-deny-camera", ids);
        Assert.Contains("privacy-consent-deny-microphone", ids);
        Assert.Contains("perf-enable-windowed-games-opt", ids);
        Assert.Contains("ui-enable-classic-volume-mixer", ids);

#if STORE_BUILD
        Assert.DoesNotContain("perf-disable-dynamic-tick", ids);
        Assert.DoesNotContain("ui-context-add-take-ownership", ids);
#else
        Assert.Contains("perf-disable-dynamic-tick", ids);
        Assert.Contains("ui-context-add-take-ownership", ids);
#endif

        foreach (var tweak in builtIn)
        {
            var en = CatalogLocalization.GetTweakText(tweak, "en");
            Assert.False(string.IsNullOrWhiteSpace(en.Title), $"Missing EN title for {tweak.Id}");
            Assert.False(string.IsNullOrWhiteSpace(en.Description), $"Missing EN description for {tweak.Id}");
        }
    }

    [Fact]
    public void US3_WingetUpgrader_ParsesUpgradeTable_And_RejectsInvalidIds()
    {
        const string sample = """
            Name                        Id                      Version     Available   Source
            -----------------------------------------------------------------------------------
            7-Zip 24.08 (x64)           7zip.7zip               24.08       24.09       winget
            Git                         Git.Git                 2.46.0      2.47.1      winget
            Bad App                     bad;calc                1.0         2.0         winget
            UpToDate App                Foo.Bar                 3.0         3.0         winget
            2 upgrades available.
            """;

        var parsed = ToolboxServices.ParseWingetUpgrades(sample);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("7zip.7zip", parsed[0].Id);
        Assert.Equal("24.08 → 24.09", parsed[0].VersionTransition);
        Assert.Equal("Git.Git", parsed[1].Id);
    }

    [Fact]
    public void US3_SystemRepairService_DetectsAndUnlocksPolicyLocksInMemory()
    {
        var reg = new InMemoryReg();
        reg.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr", RegistryDataType.DWord, 1);
        reg.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, @"Software\Policies\Microsoft\Windows\System", "DisableCMD", RegistryDataType.DWord, 1);

        var repair = new SystemRepairService(reg, new NoOpRunner());
        var before = repair.InspectPolicyLocks();
        Assert.Equal(2, before.Count(l => l.IsLocked));

        var (unlocked, _) = repair.UnlockAllPolicyLocks();
        Assert.Equal(2, unlocked);

        var after = repair.InspectPolicyLocks();
        Assert.All(after, l => Assert.False(l.IsLocked));
    }

    [Fact]
    public async Task US4_ContextMenu_DiskAnalyzer_BatteryHealth_And_MsiMode_WorkOffline()
    {
        // 1. ContextMenuService non-destructive LegacyDisable toggle
        var reg = new InMemoryReg();
        var ctxSvc = new ContextMenuService(reg);
        var sampleShell = new ContextMenuEntry("7-Zip", "Files (*)", "Shell", RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell\7Zip", "7zfm.exe", true);
        var (disOk, _) = await ctxSvc.SetEntryEnabledAsync(sampleShell, enabled: false);
        Assert.True(disOk);
        Assert.True(reg.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, sampleShell.RegistryPath, "LegacyDisable").Exists);

        var (enOk, _) = await ctxSvc.SetEntryEnabledAsync(sampleShell, enabled: true);
        Assert.True(enOk);
        Assert.False(reg.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, sampleShell.RegistryPath, "LegacyDisable").Exists);

        // 2. DiskAnalyzerService sorts folders by size accurately
        var tempDir = Path.Combine(Path.GetTempPath(), "ApriDiskTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(tempDir, "SmallDir"));
            Directory.CreateDirectory(Path.Combine(tempDir, "BigDir"));
            File.WriteAllBytes(Path.Combine(tempDir, "SmallDir", "a.bin"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(tempDir, "BigDir", "b.bin"), new byte[10240]);

            var diskSvc = new DiskAnalyzerService();
            var folders = await diskSvc.AnalyzeTopFoldersAsync(tempDir, maxResults: 10);
            Assert.Equal(2, folders.Count);
            Assert.Equal("BigDir", folders[0].Name);
            Assert.Equal(10240, folders[0].SizeBytes);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }

        // 3. BatteryHealthService XML parsing
        const string batteryXml = """
            <BatteryReport>
              <Batteries>
                <Battery>
                  <Id>BAT0</Id>
                  <Manufacturer>ASUSTeK</Manufacturer>
                  <DesignCapacity>76000</DesignCapacity>
                  <FullChargeCapacity>68400</FullChargeCapacity>
                  <CycleCount>142</CycleCount>
                </Battery>
              </Batteries>
            </BatteryReport>
            """;
        var bat = BatteryHealthService.ParseBatteryReportXml(batteryXml);
        Assert.True(bat.HasBattery);
        Assert.Equal(10.0, bat.WearPercent);
        Assert.Equal(90.0, bat.HealthPercent);
        Assert.Equal(142, bat.CycleCount);

        // 4. MsiModeService respects StoreBuild gate and toggles MSISupported
        var msiSvc = new MsiModeService(reg);
        var pciDev = new PciMsiDevice("NVIDIA RTX", "GPU", @"PCI\VEN_10DE", @"SYSTEM\CurrentControlSet\Enum\PCI\VEN_10DE\0000\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties", false);
        var (msiOk, _) = await msiSvc.SetMsiSupportedAsync(pciDev, enable: true);
#if STORE_BUILD
        Assert.False(msiOk);
#else
        Assert.True(msiOk);
        Assert.Equal(1, reg.ReadValue(RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, pciDev.RegistrySubKey, "MSISupported").Value);
#endif
    }

    [Fact]
    public async Task US5_SelfUpdateService_ValidatesUrl_Sha256_And_StoreGate()
    {
        const string sums = """
            0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF  ApriTweaker-win-x64-standalone.exe
            FEDCBA9876543210FEDCBA9876543210FEDCBA9876543210FEDCBA9876543210  ApriTweaker-win-x64-lite.exe
            """;
        Assert.Equal(
            "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF",
            SelfUpdateService.ParseSha256Sums(sums, "ApriTweaker-win-x64-standalone.exe"));
        Assert.Null(SelfUpdateService.ParseSha256Sums(sums, "missing.exe"));

        var payload = "ApriTweaker-v5-test-binary"u8.ToArray();
        var validHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload));
        Assert.True(SelfUpdateService.VerifySha256Bytes(payload, validHash));
        Assert.False(SelfUpdateService.VerifySha256Bytes(payload, new string('0', 64)));

        using var updater = new SelfUpdateService();
        var (badUrlOk, _) = await updater.DownloadVerifyAndApplyAsync("https://evil.example/ApriTweaker.exe", validHash);
        Assert.False(badUrlOk);

        var (badHashOk, _) = await updater.DownloadVerifyAndApplyAsync("https://github.com/Aprilarius/apritweak/releases/download/v5.0.0/ApriTweaker.exe", "short");
        Assert.False(badHashOk);
    }

    private sealed class InMemoryReg : IRegistryAccessor
    {
        private readonly Dictionary<string, object> _values = new(StringComparer.OrdinalIgnoreCase);
        private static string Key(RegistryHiveKind h, string sub, string name) => $"{h}|{sub}|{name}";

        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _values.TryGetValue(Key(hive, subKey, valueName), out var v) ? new(true, RegistryDataType.DWord, v) : new(false, null, null);

        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) =>
            _values[Key(hive, subKey, valueName)] = value;

        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            _values.Remove(Key(hive, subKey, valueName));
    }

    private sealed class NoOpRunner : ICommandRunner
    {
        public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(string command, bool usePowerShell = false, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, "OK", string.Empty));

        public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(string executablePath, IReadOnlyList<string> arguments, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default) =>
            Task.FromResult((0, "OK", string.Empty));
    }
}
