# ApriTweaker — Backup, Restore & Rollback Audit

## Verified Strengths
1. **Baseline Preservation (`EnsureBaselineBackupAsync` + `JsonBackupStore.SaveBaselineIfMissingAsync`)**: Re-applying a tweak or changing a `Choices` value does **not** overwrite the initial baseline snapshot.
2. **Data Type & Missing vs. Zero/Empty Distinction**: `BackupEntry` records `Existed` (`true`/`false`), `ValueType`, and `SerializedValue`. `WindowsRegistryAccessor.ReadValue` uses `RegistryValueOptions.DoNotExpandEnvironmentNames`, preserving unexpanded `REG_EXPAND_SZ` tokens.
3. **Atomic Persistence (`AtomicJsonHelper`)**: Writes to a `.tmp` file and atomically moves into place; corrupt JSON files are quarantined instead of crashing.
4. **32-bit vs. 64-bit Registry Views**: `RegistryBitness` (`Registry64` / `Registry32`) is stored on every `BackupEntry` and honored during restore.
5. **Reverse-Order Restore**: `RestoreFromBackupAsync` and `RevertOperationToDefaultAsync` iterate operations/entries in reverse order (`Count - 1 .. 0`).

## Defects Found & Fixed
1. **Partial-Failure Rollback Missing (`TweakEngine.ApplyAsync` & `ApplyWithValueAsync`)** — **FIXED**:
   - *Before*: If operation `N` failed mid-way through a multi-operation tweak, earlier operations remained applied and a partial backup stayed on disk.
   - *After*: Captures `preApplySnapshot` before applying; on exception, rolls back executed operations and removes newly created baseline backup (`backupCreated = false`).
2. **Inverted `DefaultValue` on Security/Storage/UI Tweaks** — **FIXED**:
   - `sec-disable-rdp` (`fDenyTSConnections` `DefaultValue: 0 -> null` — previously opened RDP port 3389 on revert without backup).
   - `sys-enable-ssd-trim` (`DisableDeleteNotify` `DefaultValue: 1 -> null` — previously disabled TRIM on revert without backup).
   - `perf-enable-game-mode` (`AutoGameModeEnabled` `DefaultValue: 0 -> null`).
   - `ui-explorer-status-bar` (`ShowStatusBar` `DefaultValue: 0 -> null`).
   - `perf-disable-vbs-memory-integrity` (`Enabled` `DefaultValue: 1 -> null`).
   - `privacy-disable-telemetry` / `privacy-disable-ab-experiments` (`DefaultValue: 1 -> null` to avoid leaving synthetic policy keys).
3. **AchillesScript.cmd Backup List Truncation (`AchillesScript.cmd:1154`)** — **FIXED**:
   - Changed `>"%temp%\hkcu.list"` to `>>"%temp%\hkcu.list"` so earlier HKCU backup targets are not truncated.

## Remaining Limitations (Documented)
- **Command-based power tweaks** (`perf-ultimate-power-plan`, `perf-disable-core-parking`, `perf-disable-nvme-apst`) do not capture dynamic `powercfg` GUIDs/DC values in `JsonBackupStore`; revert restores standard Windows Balanced/defaults.
- **`EnvironmentPathService.CleanDeadEntries`** permanently removes dead `PATH` entries without an automatic undo snapshot (UNC and `%VAR%` entries are preserved).
- **`WindowsRegistryAccessor.DeleteValue`** deletes only the value, leaving empty subkeys if the key was newly created.
