# ApriTweaker — Risk Classification Review

## Risk Level Mapping
Project enum `ApriTweaker.Core.Enums.TweakRiskLevel`:
- **`Safe`**: Reversible change that does not disrupt normal Windows operation or core applications in supported configurations.
- **`Moderate`**: Change that may cause limited issues in specific configurations, editions, or hardware/dual-boot scenarios.
- **`Advanced`** *(High)*: Change that can disrupt important system features, app compatibility, security boundaries, or stability.
- **`Expert`** *(Critical)*: Change that can cause boot/security degradation, anticheat/TPM conflicts, or require careful recovery.

## Reclassified Tweaks

| Tweak ID | Old Risk | New Risk | Justification |
|---|---|---|---|
| `sys-enable-utc-bios-time` | `Safe` | `Moderate` | `RealTimeIsUniversal = 1` shifts system time by the local UTC offset on single-boot Windows PCs and can drift across sleep/wake and DST, breaking TLS/HTTPS, 2FA, and VPN. Dual-Boot only. |
| `sec-disable-rdp` | `Safe` | `Moderate` | Can lock out remote administration; previously had `DefaultValue = 0` which enabled RDP on revert without backup. |
| `perf-disable-game-dvr` | `Safe` | `Moderate` | Disables Xbox Game Bar (`AllowGameDVR = 0`), breaking AMD Ryzen dual-CCD X3D game detection and causing `ms-gamebar` link popups on Win+G. |
| `perf-disable-usb-selective-suspend` | `Safe` | `Moderate` | Disables USB Selective Suspend on **both AC and DC (battery)**, increasing laptop idle/Modern Standby battery drain. |
| `privacy-disable-save-zone-info` | `Moderate` | `Advanced` | Disabling `Zone.Identifier` (Mark of the Web) weakens SmartScreen download checks, Office Protected View, and PowerShell `RemoteSigned` execution policy. |
