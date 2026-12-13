# Microsoft Store Listing Metadata — ApriTweaker

## General Properties
- **App Name**: `ApriTweaker`
- **Publisher Display Name**: `ApriSoftware`
- **Developer / Contact Name**: `Bahadur`
- **Category**: `Utilities & tools` → `System utilities`
- **Pricing**: Free
- **Privacy Policy URL**: `https://aprilarius.github.io/apritweak/privacy.html`
- **Website URL**: `https://aprilarius.github.io/apritweak/`
- **Support Contact**: `https://github.com/Aprilarius/apritweak/issues`

---

## English (en-US)

### Short Description (≤ 100 chars)
Reversible Windows 10/11 system tweaker, ports & firewall inspector, and power suite in Material 3.

### Full Description
ApriTweaker is a modern, safety-first Windows 10 & 11 system optimization and diagnostics suite designed in Material Design 3 (Dark/Light with Windows dynamic accent).

Every tweak captures an automatic local JSON backup before applying and supports one-click rollback and full audit logging.

KEY FEATURES:
• 235+ Reversible System Tweaks across Privacy, Explorer & UI, Gaming & Performance, Services, Network, Security, and System Policies.
• 6 Curated One-Click Presets: Clean & Safe, Gaming Low-Latency, Maximum Privacy, Minimalist UI, Laptop Battery, and Sysadmin Hardening.
• Network & Firewall Power Tools: Live TCP/UDP Port & Process Inspector, one-click Windows Firewall App Blocker, DNS presets, Hosts editor, Ping/Tracert, and Winsock reset.
• System Diagnostics & Maintenance: Scheduled Tasks Inspector, PnPUtil Driver Store Manager & Backup, BSOD Event Log & Minidump Viewer, SFC/DISM repair, and Temp Cleaner.
• Custom Tweak Studio & Deployment Exporter: Build custom JSON tweaks visually and export applied tweaks + Winget apps as a single portable PowerShell (.ps1) script.
• Global Ctrl+K Command Palette for instant keyboard navigation.
• Zero Telemetry: 100% offline-first, open-source, and ad-free.

### Search Terms (max 7)
1. `windows tweaker`
2. `system optimizer`
3. `firewall blocker`
4. `port inspector`
5. `driver backup`
6. `material design`
7. `privacy`

---

## Русский (ru-RU)

### Краткое описание (≤ 100 символов)
Обратимый твикер Windows 10/11, инспектор портов, брандмауэр и системные утилиты в Material 3.

### Полное описание
ApriTweaker — современный инструмент тонкой настройки и диагностики Windows 10 и 11 в эстетике Material Design 3 (тёмная/светлая тема с поддержкой акцента Windows).

Перед каждым изменением автоматически создаётся локальная JSON-резервная копия с возможностью отката в 1 клик и полным журналом аудита.

ОСНОВНЫЕ ВОЗМОЖНОСТИ:
• 235+ обратимых твиков: приватность, Проводник и интерфейс, игры и производительность, службы, сеть, безопасность и системные политики.
• 6 готовых профилей в один клик: «Базовая гигиена», «Игровой режим», «Приватность», «Минимализм», «Ноутбук» и «Sysadmin Hardening».
• Сеть и Брандмауэр: инспектор активных TCP/UDP портов и процессов, блокировка приложений в Брандмауэре Windows в 1 клик, DNS-профили, редактор Hosts, Ping/Tracert и сброс Winsock.
• Системные инспекторы: Планировщик задач, менеджер и бэкап драйверов (PnPUtil), просмотр сбоев BSOD и Minidump, SFC/DISM и очистка временных файлов.
• Конструктор кастомных твиков и экспорт Deployment-скрипта (.ps1) с твиками и Winget-приложениями.
• Глобальная палитра команд (Ctrl+K) для мгновенного поиска.
• Нулевая телеметрия: без рекламы, с открытым исходным кодом.

### Ключевые слова (макс. 7)
1. `твикер windows`
2. `оптимизация windows`
3. `брандмауэр`
4. `инспектор портов`
5. `бэкап драйверов`
6. `приватность`
7. `material design`

---

## Certification Notes for Reviewers (Partner Center)
> Please paste this into "Notes for certification" in Partner Center:

ApriTweaker is an open-source Windows system configuration and diagnostics utility (GitHub: https://github.com/Aprilarius/apritweak).
- `runFullTrust` and `allowElevation` capabilities are required because the app reads/writes user-requested HKLM registry policies, manages user-created Windows Firewall rules (`ApriTweaker_Block_*`), exports drivers via `pnputil.exe`, and runs `sfc`/`dism` diagnostics with UAC elevation.
- Store Edition strictly excludes any Windows Defender disabling, TrustedInstaller escalation, permanent Windows Update disabling, and out-of-Store self-updating.
- All changes are user-initiated, previewed beforehand, and automatically backed up to `%LocalAppData%\ApriTweaker\Backups\` for one-click rollback.
- No account or login is required to test the application.

## IARC Age Rating Answers
- Violence / Fear / Sexuality / Gambling / Language / Drugs: **No**
- User-to-user interaction / Sharing personal info / In-app purchases: **No**
- Expected rating: **PEGI 3 / ESRB Everyone / USK 0 / 0+**
