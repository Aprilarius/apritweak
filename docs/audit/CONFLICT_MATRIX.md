# ApriTweaker — Conflict Matrix

| ID | Tweak A | Tweak B | Kind | Technical Details & Resolution |
|---|---|---|---|---|
| C-01 | `ui-taskbar-never-combine` | `ui-taskbar-combine-when-full` *(removed)* | Shared Registry Value | Both wrote `HKCU\...\Advanced\TaskbarGlomLevel`. Resolved by removing `ui-taskbar-combine-when-full` (`ui-taskbar-never-combine` already exposes all `0`/`1`/`2` choices). |
| C-02 | `privacy-disable-explorer-search-history` | `debloat-disable-start-webview2` | Shared Policy (`DisableSearchBoxSuggestions`) | Both set `DisableSearchBoxSuggestions = 1` (HKCU vs HKLM). HKLM overrides HKCU on revert. Flagged by `TweakConflictDetector`. |
| C-03 | `perf-disable-hibernation` | `perf-disable-fast-startup` | Semantic Overlap | `powercfg /hibernate off` disables Fast Startup (`HiberbootEnabled`); reverting hibernation can re-enable Fast Startup. Flagged by `TweakConflictDetector`. |
| C-04 | `perf-disable-superfetch-registry` | `svc-disable-sysmain` | Semantic / Legacy Overlap | `EnableSuperfetch` registry key is deprecated since Win8; `SysMain` service controls Superfetch. Flagged by `TweakConflictDetector`. |
| C-05 | `perf-disable-game-dvr` | `perf-disable-fullscreen-optimizations` | Shared Key (`GameConfigStore`) | Both mutate values under `HKCU\System\GameConfigStore`. Flagged by `TweakConflictDetector`. |
| C-06 | `debloat-disable-settings-365-ads` | `AchillesScript.cmd` (`SettingsPageVisibility`) | Shared Policy String | `debloat-disable-settings-365-ads` writes `SettingsPageVisibility = "hide:home"`, which would overwrite `hide:windowsdefender` if both are used. |
| C-07 | `ai-disable-edge-ai` / `ai-disable-edge-bloat` | `ToolboxServices.RestoreEdgeDefaultsAsync` | Shared Edge Policies | `RestoreEdgeDefaultsAsync` deletes `HKLM\SOFTWARE\Policies\Microsoft\Edge` values directly without updating `TweakEngine` backups. |
