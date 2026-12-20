# Changelog

All notable changes to **ApriTweaker** by **ApriSoftware** are documented in this file.

## [6.3.0] - 2026-12-20
### Added
- **HWMonitor-style Live Sensors Table (`Датчики (Live)`):**
  - 5-column real-time table (**Sensor | Current | Min (Today) | Average | Max (Today)**) with 1-second flicker-free in-place updates and auto-start/auto-pause on tab navigation.
  - Persistent daily Min/Avg/Max tracking (`%LocalAppData%\ApriTweaker\sensor-daily-stats.json`, auto-resets at midnight + manual Reset button).
  - 6 grouped sensor categories (zero kernel drivers): **CPU** (Utilization %, live Turbo Boost MHz, ACPI Thermal), **Memory** (Load %, Used GB, Available GB), **GPU** (3D Engine %, Dedicated VRAM GB, Shared MB), **Storage** (NVMe/SATA temps °C, Active Time %, Read/Write MB/s), **Network** (live RX/TX KB/s), and **System** (Processes, Threads).

### Fixed
- **CPU & Socket Accuracy:** Decodes SMBIOS socket codes (`U3E1 → LGA 1700 (U3E1)`, `LGA 1200`, `LGA 1851`, `AM4`, `AM5`), reads live Turbo Boost clock via `PercentProcessorPerformance`, and checks `HypervisorPresent` for accurate virtualization detection under Hyper-V/WSL2.
- **True SSD Health (SATA + NVMe):** Reads real SATA SSD wear via `MSStorageDriver_ATAPISmartData` (ID `169/231/233/202/177`) and real NVMe SMART Log Page `0x02` (`PercentageUsed`, `PowerOnHours`, `Temperature`, `MediaErrors`) via native Windows `IOCTL_STORAGE_QUERY_PROPERTY`; stops displaying fake SSD wear on HDDs/USB drives.
- **RAM / SPD:** Displays DDR speed in `MT/s`, detects channel mode (`Dual Channel`), and widens slot column (`MinWidth=165`) to prevent clipping.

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
