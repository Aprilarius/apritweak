# Microsoft Store Submission Checklist — ApriTweaker

## 1. Pre-Submission Local Verification
- [ ] Run standard tests: `dotnet test -c Release` (100% pass, 0 warnings)
- [ ] Run Store Edition tests: `dotnet test -c Release -p:StoreBuild=true` (100% pass, 0 warnings)
- [ ] Verify Store PNG assets exist in `packaging/msix/Assets/` (`Generate-StoreAssets.ps1`)
- [ ] Build Store MSIX package locally:
  ```powershell
  powershell -ExecutionPolicy Bypass -File packaging\msix\Build-Msix.ps1 `
      -IdentityName "<PartnerCenter-PackageIdentityName>" `
      -Publisher "<PartnerCenter-PublisherCN>"
  ```
- [ ] Optional: Sideload-test signed dev MSIX (`-SignDev`) and run Windows App Certification Kit (WACK):
  ```powershell
  & "C:\Program Files (x86)\Windows Kits\10\App Certification Kit\appcert.exe" test -apptype desktop -packagefullname <PackageFullName> -reportoutputpath publish\msix\wack-report.xml
  ```

## 2. Publish Privacy Policy Online (when ready to push to GitHub)
- [ ] Push `docs/privacy.html` to `main` so `https://aprilarius.github.io/apritweak/privacy.html` returns HTTP 200.

## 3. Partner Center Setup
- [ ] Sign in to [Microsoft Partner Center](https://partner.microsoft.com/dashboard) and complete Individual Developer identity verification.
- [ ] Reserve app name **ApriTweaker** under *Apps and games → New product*.
- [ ] Copy official `Package/Identity/Name` and `Package/Identity/Publisher` from *Product Management → Product Identity*.
- [ ] Rebuild `.msix` with those exact `-IdentityName` and `-Publisher` values (do NOT sign with self-signed cert when uploading to Partner Center — Microsoft signs the Store package automatically).
- [ ] Fill out Store Listings (RU & EN) using `packaging/store/LISTING_RU_EN.md`.
- [ ] Capture and upload 3–5 clean `1920x1080` PNG screenshots of the app (Dashboard, Tweaks, Ports/Firewall, Toolbox, Ctrl+K Palette).
- [ ] Complete IARC Age Rating questionnaire.
- [ ] Paste the Reviewer Certification Notes from `packaging/store/LISTING_RU_EN.md` explaining `runFullTrust` + `allowElevation`.
- [ ] Submit for certification (typical review time: 1–3 business days).
