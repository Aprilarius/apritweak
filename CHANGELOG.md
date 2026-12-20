# Changelog

All notable changes to **ApriTweaker** by **ApriSoftware** are documented in this file.

## [6.2.2] - 2026-12-20
### Added
- **System Info & Hardware Inspector (`О системе` — HWiNFO + CrystalDiskInfo style):**
  - **8 Subsections:** Overview, CPU, RAM (per-slot SPD), GPU & Monitors (EDID), Drives & S.M.A.R.T., Motherboard/BIOS & Battery, Network/Audio & Problem Device Detector, and Live Sensors (2-second refresh with automatic stop on leave).
  - **100% Driver-Free Native APIs:** Zero kernel drivers (anti-cheat & Microsoft Store safe).
  - **Export:** Full PC diagnostics passport export to `.txt` and `.json`.
  - **Command Palette (`Ctrl+K`)** integration and full RU / EN localization.
  - **Unit Tests:** Added `SystemInfoServiceTests` (103/103 tests passing in both Release and StoreBuild modes).

### Fixed
- Fixed S.M.A.R.T. disk temperature, SSD wear %, and power-on hours retrieval by querying `MSFT_StorageReliabilityCounter` via `GetRelated()` on `MSFT_PhysicalDisk`.
- Added 64-bit Registry `HardwareInformation.qwMemorySize` / `MemorySize` support for accurate >4 GB GPU VRAM detection (bypassing 32-bit WMI cap).
- Fixed 1 TB drive display threshold (`1024^4` binary TiB so 1 TB drives display as `931 GB` instead of `0.91 TB`).
- Added EDID monitor manufacturer decoding (`AUS → ASUS`, `GSM → LG`, `SAM → Samsung`, etc.) and live initial sensor snapshot on tab open.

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
