# ApriTweaker — Compatibility Matrix

| Feature / Tweak Area | Win 10 22H2 | Win 11 22H2–25H2 | Home vs Pro/Enterprise | Hardware / Config Notes |
|---|---|---|---|---|
| **UTC BIOS Time (`RealTimeIsUniversal`)** | Supported | Supported | All Editions | **Dual-Boot with Linux/macOS only.** Single-boot Windows or Sleep/DST can cause multi-hour clock jumps. |
| **Telemetry `AllowTelemetry = 0`** | Clamped to `1` on Home/Pro | Clamped to `1` on Home/Pro | `0` enforced on Enterprise/Education only | Use `svc-disable-diagtrack` for service-level suppression. |
| **Group Policy Keys (`SOFTWARE\Policies\...`)** | Partial on Home | Partial on Home | Full on Pro/Enterprise/Education | Policies like `NoLockScreen`, `DisableWindowsConsumerFeatures`, `DisableAIDataAnalysis`, `HideRecommendedSection` are ignored on Home. |
| **3D Objects in This PC (`ui-explorer-hide-3d-objects`)** | Supported | Removed in Win 11 | All Editions | Gated with `MaxWindowsBuild = 19045`. |
| **Windows Recall / Click to Do** | Unsupported | Supported (24H2+ / Copilot+ PC) | Pro/Enterprise/Edu policy; Home uses shell key | Gated with `MinWindowsBuild` (`22631` / `26100`). |
| **CPU Core Parking (`CPMINCORES = 100`)** | Supported | Supported | All Editions | **Not recommended for AMD Ryzen 7900X3D/7950X3D/9950X3D** (relies on parking non-V-Cache CCD). |
| **Power Throttling Off (`PowerThrottlingOff = 1`)** | Supported | Supported | All Editions | Disables EcoQoS on Intel 12th+ Gen hybrid P+E CPUs; drains laptop battery. |
| **USB Selective Suspend / PCIe ASPM** | Supported | Supported | All Editions | Modifies DC (battery) index; drains Modern Standby (S0ix) laptops. |
| **HVCI / Memory Integrity (`perf-disable-vbs-memory-integrity`)** | Supported | Supported | All Editions | Required by kernel anticheats such as Riot Vanguard on Windows 11. |
| **NTP Pool (`sys-sync-time-pool-ntp`)** | Supported | Supported | Workgroup only | Ignored on Active Directory domain-joined PCs (`NT5DS`). |
| **Print Spooler (`svc-disable-print-spooler`)** | Supported | Supported | All Editions | Also disables **Microsoft Print to PDF** and **XPS Document Writer**. |
| **Windows Search (`svc-disable-wsearch`)** | Supported | Supported | All Editions | Breaks Start/Explorer indexed search and **classic Outlook** desktop search. |
