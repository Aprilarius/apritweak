# ApriTweaker — Audit Changelog

All changes implemented on branch `audit/full-system-safety`:

## Engine & Services
- `src/ApriTweaker.Engine/Services/TweakEngine.cs`: Added automatic rollback of partially executed operations and cleanup of newly created baseline backups when `ApplyAsync` or `ApplyWithValueAsync` fails mid-way.
- `src/ApriTweaker.Engine/Services/SystemServices.cs`: Fixed `ToolboxServices.ToggleWindowsServiceStateAsync` to verify actual `ServiceControllerStatus` after polling instead of unconditionally returning success on timeout.
- `src/ApriTweaker.UI/ViewModels/WindowsUpdateViewModel.cs`: Handled protected `WaaSMedicSvc` Access Denied gracefully in `DisableUpdatesCompletelyAsync` so `NoAutoUpdate = 1` and UI status still update with a clear warning.
- `src/ApriTweaker.UI/Services/CliRunner.cs`: Filtered `--preset` tweaks by `MinWindowsBuild`/`MaxWindowsBuild` against `CurrentOsBuild` so cross-version presets (e.g. `preset-clean-safe` on Windows 10) do not fail with `Unsupported`.
- `src/ApriTweaker.UI/Resources/Scripts/AchillesScript.cmd`: Fixed `>` truncation bug on line 1154 (`>>"%temp%\hkcu.list"`).

## Conflict Detection & UI Warnings
- `src/ApriTweaker.Catalog/TweakConflictDetector.cs`: Added catalog conflict detector for shared registry targets and semantic overlaps.
- `src/ApriTweaker.UI/ViewModels/MainViewModel.cs`: Added Administrator elevation pre-check warning and `TweakConflictDetector` conflict/overlap warning in `OpenBatchPreview`.

## Catalog, Risk Levels, Defaults & Presets
- `src/ApriTweaker.Catalog/Providers/NetworkSecuritySystemTweaksProvider.cs`:
  - `sys-enable-utc-bios-time`: Reclassified `Safe` -> `Moderate`, added explicit Dual-Boot & ±UTC-offset sleep/reboot warning.
  - `sec-disable-rdp`: Reclassified `Safe` -> `Moderate`, fixed `DefaultValue` `0` -> `null`.
  - `sys-enable-ssd-trim`: Fixed `DefaultValue` `1` -> `null`.
  - `sys-sync-time-pool-ntp`: Added `RequiresRestart` and domain/AD note.
  - `sec-enable-controlled-folder-audit`: Clarified `PUAProtection` details.
- `src/ApriTweaker.Catalog/Providers/PerformanceAndGamingTweaksProvider.cs`:
  - `perf-enable-game-mode`: Fixed `DefaultValue` `0` -> `null`.
  - `perf-disable-vbs-memory-integrity`: Fixed `DefaultValue` `1` -> `null` and added anticheat (Riot Vanguard) warning.
  - `perf-disable-game-dvr`: Reclassified `Safe` -> `Moderate`, added `RequiresSignOut` and Ryzen X3D / `ms-gamebar` warning.
  - `perf-disable-usb-selective-suspend`: Reclassified `Safe` -> `Moderate`, added laptop DC battery warning.
  - `perf-disable-pcie-aspm`: Fixed DC revert value `1` -> `2` and added S0ix laptop warning.
  - `perf-disable-core-parking`: Added AMD Ryzen dual-CCD X3D warning.
  - `perf-disable-power-throttling`: Added Intel hybrid P+E & laptop warning.
  - `perf-disable-startup-delay`: Added `RequiresSignOut`.
  - `perf-disable-superfetch-registry`: Clarified legacy/deprecated status.
- `src/ApriTweaker.Catalog/Providers/InterfaceTweaksProvider.cs`:
  - Removed conflicting `ui-taskbar-combine-when-full` and added `ui-explorer-show-full-path-title`.
  - `ui-explorer-status-bar`: Fixed `DefaultValue` `0` -> `null`.
  - `ui-explorer-hide-3d-objects`: Added `MaxWindowsBuild = 19045`.
  - `ui-disable-lockscreen`: Added Home edition note.
  - `ui-wallpaper-quality-100`: Added `RequiresSignOut`.
- `src/ApriTweaker.Catalog/Providers/ServicesAndTasksTweaksProvider.cs`:
  - Clarified side effects for `svc-disable-print-spooler` (Print to PDF/XPS), `svc-disable-wsearch` (Start/Outlook search), and `svc-disable-xbox-services` (Manual-start; Store/Xbox Live).
- `src/ApriTweaker.Catalog/Providers/PrivacyTweaksProvider.cs`:
  - `privacy-disable-save-zone-info`: Reclassified `Moderate` -> `Advanced`, added `RequiresExplorerRestart` and SmartScreen/Office/PowerShell warning.
  - `privacy-disable-telemetry`: Added `RequiresRestart`, edition note, and `DefaultValue = null`.
  - `privacy-disable-ab-experiments`: Fixed `DefaultValue` `1` -> `null` and noted MDM scope.
  - `privacy-disable-bing-search`, `privacy-disable-cortana-policy`, `privacy-disable-explorer-search-history`: Clarified legacy/actual scope.
- `src/ApriTweaker.Catalog/Providers/AiAndDebloatTweaksProvider.cs`:
  - `ai-disable-click-to-do`: Fixed HKCU path to `Software\Microsoft\Windows\Shell\ClickToDo`.
  - `debloat-disable-phone-link-start`: Fixed HKCU path/value to `Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe\IsEnabled`.
  - `ai-disable-recall`: Added `RequiresRestart` and edition note.
  - `ai-disable-edge-bloat`, `debloat-disable-settings-365-ads`, `debloat-hide-new-outlook-toggle`: Corrected descriptions.
- `src/ApriTweaker.Catalog/TweakCatalog.cs` & `CatalogLocalization.en.json`:
  - Updated `preset-clean-safe` (`privacy-disable-explorer-search-history`) and `preset-gaming-latency` (removed `sys-disable-driver-updates-wu`, `svc-disable-sysmain`, `perf-disable-usb-selective-suspend`).

## Tests
- `tests/ApriTweaker.Tests/FullSafetyAuditTests.cs`: Added 7 regression and safety verification tests.
