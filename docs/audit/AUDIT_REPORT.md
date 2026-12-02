# ApriTweaker — Full Safety, Stability & Compatibility Audit Report

**Branch:** `audit/full-system-safety`  
**Audit Priority:** `System Stability > Reversibility > Compatibility > Security > Performance > Convenience`

## 1. Executive Summary
- **Total Built-in Tweaks Audited:** **200** (100% coverage across all 6 providers; `ui-taskbar-combine-when-full` removed as a duplicate conflict and replaced with `ui-explorer-show-full-path-title`).
- **Build & Automated Tests:** `dotnet test --verbosity normal` passed **76/76** tests (**0 warnings, 0 errors**).
- **Root-Cause Confirmation (`sys-enable-utc-bios-time`):** Confirmed that `RealTimeIsUniversal = 1` was misclassified as `Safe` without a Dual-Boot-only warning, causing Windows to interpret local hardware RTC time as UTC and shift system time by the local UTC offset (e.g., ±4 hours) on reboot/sleep/DST. Reclassified to `Moderate` with explicit RU/EN warnings.

## 2. Confirmed Defects & Implemented Fixes

### Defect 1: `sys-enable-utc-bios-time` (`RealTimeIsUniversal`) Misclassified as `Safe`
- **File & Line:** `src/ApriTweaker.Catalog/Providers/NetworkSecuritySystemTweaksProvider.cs:532`
- **Severity:** High | **Confidence:** High
- **Issue:** `RealTimeIsUniversal = 1` switches Windows RTC interpretation to UTC. On single-boot Windows PCs, this shifts the clock by the timezone offset until NTP syncs and can drift across sleep/wake and DST, breaking TLS/HTTPS, 2FA, and VPN.
- **Affected Windows:** Windows 10 22H2, Windows 11 21H2–25H2.
- **Fix Implemented:** Reclassified `RiskLevel` from `Safe` to `Moderate`; updated RU/EN `Title`, `Description`, and `Details` with an explicit Dual-Boot-only warning.
- **Test Result:** Verified by `FullSafetyAuditTests.AuditRegressions_RealTimeIsUniversal_InvertedDefaults_And_Paths` (Passed).
- **Reference:** Microsoft Learn / Windows Time & RTC behavior on dual-boot systems.

### Defect 2: `sec-disable-rdp` (`fDenyTSConnections`) Inverted Default Opens Port 3389 on Revert
- **File & Line:** `src/ApriTweaker.Catalog/Providers/NetworkSecuritySystemTweaksProvider.cs:581`
- **Severity:** Critical (Security) | **Confidence:** High
- **Issue:** `DefaultValue` was `0` (RDP enabled). Reverting without a baseline backup silently enabled incoming Remote Desktop on port 3389.
- **Fix Implemented:** Changed `DefaultValue` to `null` and reclassified `RiskLevel` to `Moderate`.
- **Test Result:** Verified by `FullSafetyAuditTests.AuditRegressions_RealTimeIsUniversal_InvertedDefaults_And_Paths` (Passed).

### Defect 3: `sys-enable-ssd-trim` (`DisableDeleteNotify`) Inverted Default Disables TRIM on Revert
- **File & Line:** `src/ApriTweaker.Catalog/Providers/NetworkSecuritySystemTweaksProvider.cs:597`
- **Severity:** High (Storage) | **Confidence:** High
- **Issue:** `DefaultValue` was `1` (TRIM disabled), whereas Windows enables TRIM (`0`) by default.
- **Fix Implemented:** Changed `DefaultValue` to `null`.
- **Test Result:** Verified by `FullSafetyAuditTests` (Passed).

### Defect 4: `TweakEngine` Missing Partial-Failure Rollback on Multi-Operation Tweaks
- **File & Line:** `src/ApriTweaker.Engine/Services/TweakEngine.cs:165, 426`
- **Severity:** High (Reversibility) | **Confidence:** High
- **Issue:** If operation #2 of a multi-op tweak threw (e.g., `UnauthorizedAccessException` on HKLM), operation #1 (HKCU) remained mutated on disk.
- **Fix Implemented:** Added `preApplySnapshot` capture and automatic rollback + orphaned baseline backup cleanup in both `ApplyAsync` and `ApplyWithValueAsync`.
- **Test Result:** Verified by `FullSafetyAuditTests.TweakEngine_PartialFailure_RollsBackFirstOperation_And_CleansNewBackup` (Passed).

### Defect 5: Direct Intra-Catalog Conflict on `TaskbarGlomLevel`
- **File & Line:** `src/ApriTweaker.Catalog/Providers/InterfaceTweaksProvider.cs:501, 926`
- **Severity:** Medium | **Confidence:** High
- **Issue:** `ui-taskbar-combine-when-full` wrote `TaskbarGlomLevel = 1`, directly conflicting with `ui-taskbar-never-combine` (which already provides `0`/`1`/`2` choices).
- **Fix Implemented:** Removed `ui-taskbar-combine-when-full` and added `ui-explorer-show-full-path-title`; added `TweakConflictDetector` to surface remaining shared-target/semantic overlaps in UI batch preview.
- **Test Result:** Verified by `FullSafetyAuditTests.ConflictDetector_IdentifiesKnownConflicts_And_NoTaskbarGlomDuplicate` (Passed).

### Defect 6: Wrong Registry Paths on `ai-disable-click-to-do` and `debloat-disable-phone-link-start`
- **File & Line:** `src/ApriTweaker.Catalog/Providers/AiAndDebloatTweaksProvider.cs:60, 185`
- **Severity:** Medium (Effectiveness) | **Confidence:** High
- **Issue:** `ai-disable-click-to-do` wrote to `Explorer\Advanced\DisableClickToDo` instead of `Software\Microsoft\Windows\Shell\ClickToDo`; `debloat-disable-phone-link-start` wrote `Start\ShowMobileDevices` instead of `Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe\IsEnabled`.
- **Fix Implemented:** Corrected both registry paths/value names.
- **Test Result:** Verified by `FullSafetyAuditTests` (Passed).

### Defect 7: `privacy-disable-save-zone-info` Underclassified as `Moderate`
- **File & Line:** `src/ApriTweaker.Catalog/Providers/PrivacyTweaksProvider.cs:269`
- **Severity:** High (Security) | **Confidence:** High
- **Issue:** Disabling `Zone.Identifier` disables Mark of the Web across SmartScreen, Office Protected View, and PowerShell `RemoteSigned`.
- **Fix Implemented:** Reclassified to `Advanced`, added `RequiresExplorerRestart` and explicit security warning.

### Defect 8: `preset-gaming-latency` Included Unrelated Driver-Update Block & Laptop/HDD Hazards
- **File & Line:** `src/ApriTweaker.Catalog/TweakCatalog.cs:108`
- **Severity:** Medium | **Confidence:** High
- **Issue:** Included `sys-disable-driver-updates-wu`, `svc-disable-sysmain`, and `perf-disable-usb-selective-suspend` without hardware/laptop warnings.
- **Fix Implemented:** Removed those 3 tweaks from `preset-gaming-latency` and updated `CliRunner` to filter `--preset` by OS build.

### Defect 9: `ToolboxServices.ToggleWindowsServiceStateAsync` & `WindowsUpdateViewModel` Error Handling
- **File & Line:** `src/ApriTweaker.Engine/Services/SystemServices.cs:915`, `src/ApriTweaker.UI/ViewModels/WindowsUpdateViewModel.cs:462`
- **Severity:** Medium | **Confidence:** High
- **Issue:** `ToggleWindowsServiceStateAsync` returned `true` after 8s timeout even if status never changed; `DisableUpdatesCompletelyAsync` aborted before writing `NoAutoUpdate = 1` when `WaaSMedicSvc` threw Access Denied.
- **Fix Implemented:** Fixed timeout status check and graceful `WaaSMedicSvc` handling.

### Defect 10: `AchillesScript.cmd` Backup List Truncation (`>`)
- **File & Line:** `src/ApriTweaker.UI/Resources/Scripts/AchillesScript.cmd:1154`
- **Severity:** Medium | **Confidence:** High
- **Issue:** Used `>` instead of `>>`, truncating `%temp%\hkcu.list` during backup enumeration.
- **Fix Implemented:** Changed `>` to `>>`.

## 3. Additional Audit Artifacts
- [TWEAK_INVENTORY.csv](TWEAK_INVENTORY.csv) — Full 200-tweak inventory.
- [RISK_CLASSIFICATION.md](RISK_CLASSIFICATION.md) — Risk reclassifications.
- [COMPATIBILITY_MATRIX.md](COMPATIBILITY_MATRIX.md) — Windows 10/11, Edition, and Hardware matrix.
- [CONFLICT_MATRIX.md](CONFLICT_MATRIX.md) — Intra-catalog and cross-provider conflicts.
- [ROLLBACK_AUDIT.md](ROLLBACK_AUDIT.md) — Backup/Restore/Rollback audit.
- [TEST_REPORT.md](TEST_REPORT.md) — Build and test results.
- [CHANGELOG_AUDIT.md](CHANGELOG_AUDIT.md) — Complete list of code changes.
