# ApriTweaker — Test Report

## Summary
- **Command:** `dotnet test --verbosity normal`
- **Build Result:** 0 Warnings, 0 Errors
- **Total Tests:** **76**
- **Passed:** **76**
- **Failed:** **0**
- **Skipped:** **0**

## Test Suites Executed
1. `CatalogIntegrityTests` — Verifies 200+ unique tweak IDs, valid operations, `AppliedValue != DefaultValue`, `RequiresAdmin`, `RequiresExplorerRestart` on shell tweaks, preset references, `ToolboxCatalog`, and English localization coverage.
2. `TweakEngineTests` — Verifies registry apply/revert, baseline preservation on re-apply, missing value handling, and orphan backup restore.
3. `ViewModelAndThemeTests` — Verifies `MainViewModel`, `ToolboxViewModel`, `M3ThemeService`, `GitHubUpdateCheckService`, `HostsFileService`, `EnvironmentPathService`, `SystemCleanerService`, and WPF XAML dictionary loading on STA thread.
4. `Round4HardeningTests` — Verifies XAML resource keys, `DefenderSettingsViewModel` (Achilles 4 options, Defendnot escaping), `WindowsUpdateViewModel`, `CliRunner`, `CustomTweakLoader`, `ToolboxViewModel` error reporting, and `JsonAuditLogger`.
5. `FullSafetyAuditTests` *(Added in this audit)*:
   - `Catalog_AllTweaks_HaveValidUniqueIds_Operations_And_DataTypes`
   - `Catalog_AllPresets_AreConsistent_And_SafePresetContainsOnlySafeTweaks`
   - `AuditRegressions_RealTimeIsUniversal_InvertedDefaults_And_Paths`
   - `ConflictDetector_IdentifiesKnownConflicts_And_NoTaskbarGlomDuplicate`
   - `TweakEngine_PartialFailure_RollsBackFirstOperation_And_CleansNewBackup`
   - `TweakEngine_ReapplyDoesNotOverwriteOriginalBaseline_And_InvalidChoiceIsRejected`
   - `TweakEngine_ServiceAndTask_ApplyAndRevert_And_CliPresetFiltersByOsBuild`

## Not Tested in Live OS Environment
- Destructive live-OS operations (real Defender disabling via Achilles/Defendnot/Remover, real Windows Update service disabling, AppX removal, hardware powercfg/HVCI/RTC reboot cycles) were verified via code inspection and mock-based unit/integration tests rather than mutating the host Windows installation.
