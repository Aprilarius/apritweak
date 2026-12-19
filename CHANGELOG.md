# Changelog

All notable changes to **ApriTweaker** by **ApriSoftware** are documented in this file.

## [6.1.1] - 2026-12-19
### Added
- **FLBTWEAKS Section (`NavSection.FlbTweaks`):** Dedicated section with **37 reversible tweaks** (34 in Microsoft Store Edition) sourced from `flbfiles/panther`, organized into 6 internal subsections:
  - Privacy & Telemetry (6 tweaks, including 17 `ConsentStore` policies, WMI Autologgers, Cortana/WebSearch)
  - Explorer & UI (8 tweaks, including 64-bit + 32-bit This PC folder hiding, DWM colors, `Ctrl+Shift` layout)
  - Context Menu (6 tweaks, including `.bat`/`.reg` ShellNew, `Shift+RMB` Notepad/CAB/MSI, `.appx`/`.msix`/`.appxbundle`/`.msixbundle` associations)
  - Performance & Power (7 tweaks, including High Performance power plan, Hibernation off, `svchost` merge, `WSearch`/`SysMain`/`ReadyBoot`, GameDVR, Meltdown, Pagefile)
  - System & Services (6 tweaks, including Driver Search off, Store/P2P off, PowerShell `RemoteSigned`, `PcaSvc`/`dmwappushservice`, SMB Guest, `C:\Temp` redirect)
  - Security & Apps (4 tweaks, including UAC, Firewall, WMP, IE)
- **Command Palette (`Ctrl+K`) Integration:** Added quick navigation entries for **FLBTWEAKS** and **Windows Themes**.
- **Unit Tests:** Added `FlbTweaksCatalogTests` (101/101 tests passing in both Release and StoreBuild modes).

### Fixed
- `flb-sys-temp-root` now creates `%SystemDrive%\Temp` before redirecting `TEMP`/`TMP` environment variables.
- `flb-ui-hide-thispc-folders` now updates both `Registry64` and `Registry32` (`WOW6432Node`) views.
- `flb-menu-appx-msix-assoc` now includes `.appxbundle` and `.msixbundle` associations.
- Removed hardcoded `(37)` count in `S_FlbSubAll` so Store Edition displays accurate counts.
- Fixed remaining `CA1305` / `CA1826` code analysis items in `MainViewModel` and `MainViewModel.PowerSuite`.

## [6.0.2] - 2026-12-13
### Added
- **Windows Theme Manager & Studio (`Темы Windows`):**
  - **SecureUxTheme v4.0.0** status detection, Restore Point creation, and architecture-matched MSI downloader/launcher (`SecureUxTheme_x64.msi` / `ARM64` / `x86`, hidden in Store Edition).
  - **Theme Library:** 1-click `.zip`/`.theme` import (with Zip-Slip & Zip-Bomb protection), 1-click apply, safe reset to stock Windows theme, and protected deletion of custom themes.
  - **Custom Theme Studio:** Live desktop preview, base `.msstyles` selector, independent Dark/Light system & app modes, accent color + wallpaper extraction, Save & Apply, and portable `.zip` export.
- `ThumbnailImageConverter` (`BitmapCacheOption.OnLoad` + `DecodePixelWidth=360`) eliminating wallpaper file locks and 4K RAM bloat.

## [5.5.0] - 2026-12-13
### Added
- **Compact Material Design 3 UI + Hover Inspector** across all 260+ built-in tweaks.
- **Power Suite Inspectors:** Context Menu Manager, Disk Space Analyzer (with live cancel), Battery Health XML report, PCIe MSI-Mode toggle, Winget Upgrader, System Repair (Policy Unlocker + Icon/Thumbnail Cache rebuild + WinSxS/Intel Shader cleanup).
- **Self-Updater** (SHA-256 verified, Standalone only) and **Microsoft Store Edition** MSIX packaging (`StoreBuild=true`).
- Driver Auto-Update disable policy for Windows Home & Pro.

## [4.0.1] - 2026-12-03
### Added
- Network Inspector (TCP/UDP ports, Firewall app blocker, Ping/Tracert/TCP test), Driver Store Manager, BSOD & Crash Event Viewer, Custom Tweak Studio, Global Command Palette (`Ctrl+K`), Portable Mode, and Unified Deployment Script export.
