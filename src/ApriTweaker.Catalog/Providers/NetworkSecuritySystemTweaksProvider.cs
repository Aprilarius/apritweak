using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class NetworkSecuritySystemTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        // Network
        yield return new TweakDefinition
        {
            Id = "net-disable-delivery-optimization-p2p",
            Title = "Отключить P2P-раздачу обновлений Windows (Delivery Optimization)",
            Description = "Запрещает Windows использовать ваш интернет-канал для раздачи скачанных обновлений другим ПК.",
            Category = TweakCategory.Network,
            Subcategory = "Трафик и обновления",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["p2p", "delivery optimization", "обновления", "трафик"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-network-throttling",
            Title = "Снять ограничение мультимедийного сетевого троттлинга",
            Description = "Устанавливает NetworkThrottlingIndex = 0xFFFFFFFF для снижения сетевых задержек при активном аудио/видео.",
            Category = TweakCategory.Network,
            Subcategory = "Оптимизация сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["network", "throttling", "ping", "игры"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", RegistryDataType.DWord, unchecked((int)0xFFFFFFFF), 10)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-teredo",
            Title = "Отключить туннелирование Teredo",
            Description = "Отключает устаревший IPv6-туннель Teredo, который может вызывать лишние задержки (не отключайте, если используете Xbox Live Party).",
            Category = TweakCategory.Network,
            Subcategory = "Туннели и протоколы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["teredo", "ipv6", "сеть"],
            Operations =
            [
                new CommandOperation(
                    "netsh interface teredo set state disabled",
                    "netsh interface teredo set state default",
                    "(Get-NetTeredoConfiguration -ErrorAction SilentlyContinue).Type -eq 'Disabled'",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-lmhosts",
            Title = "Отключить поиск LMHOSTS и NetBIOS-помощник",
            Description = "Снижает лишние локальные широковещательные запросы в сети.",
            Category = TweakCategory.Network,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["lmhosts", "netbios", "сеть"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\NetBT\Parameters", "EnableLMHOSTS", RegistryDataType.DWord, 0, 1)
            ]
        };

        // Security
        yield return new TweakDefinition
        {
            Id = "sec-disable-bitlocker-auto",
            Title = "Запретить автоматическое шифрование BitLocker на новых дисках",
            Description = "Предотвращает принудительное автошифрование устройства при входе в аккаунт Microsoft (для чистых установок/дисков).",
            Category = TweakCategory.Security,
            Subcategory = "Диски и шифрование",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["bitlocker", "шифрование", "диск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\BitLocker", "PreventDeviceEncryption", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-autoplay",
            Title = "Отключить автозапуск (AutoPlay) для сменных носителей",
            Description = "Защищает от автоматического выполнения содержимого при подключении USB-флешек и дисков.",
            Category = TweakCategory.Security,
            Subcategory = "Защита носителей",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["autoplay", "usb", "автозапуск", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-smbv1",
            Title = "Отключить устаревший небезопасный протокол SMBv1",
            Description = "Закрывает старую уязвимую версию протокола обмена файлами SMBv1 (WannaCry/EternalBlue).",
            Category = TweakCategory.Security,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["smb1", "smbv1", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-controlled-folder-audit",
            Title = "Включить защиту от потенциально нежелательных программ (PUA) в Defender",
            Description = "Активирует блокировку рекламного и потенциально нежелательного ПО (PUAProtection) в Windows Defender.",
            Details = "Управляет политикой Defender PUAProtection = 1 (не Controlled Folder Access).",
            Category = TweakCategory.Security,
            Subcategory = "Windows Defender",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["defender", "pua", "антивирус", "защита"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows Defender", "PUAProtection", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-uac-dimming",
            Title = "Отключить затемнение рабочего стола при запросах UAC",
            Description = "Запросы прав администратора появляются мгновенно в текущем контексте без переключения на защищённый экран.",
            Category = TweakCategory.Security,
            Subcategory = "UAC и политики",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["uac", "затемнение", "администратор"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "PromptOnSecureDesktop", RegistryDataType.DWord, 0, 1)
            ]
        };

        // System & Updates
        yield return new TweakDefinition
        {
            Id = "sys-enable-long-paths",
            Title = "Включить поддержку длинных путей NTFS (> 260 символов)",
            Description = "Снимает устаревшее ограничение MAX_PATH в 260 символов для современных программ и инструментов разработки.",
            Category = TweakCategory.System,
            Subcategory = "Файловая система",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["ntfs", "longpaths", "пути", "разработка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-prevent-auto-reboot-updates",
            Title = "Запретить принудительную автоперезагрузку после обновлений Windows",
            Description = "Windows не будет самопроизвольно перезагружаться, пока вы вошли в систему.",
            Category = TweakCategory.System,
            Subcategory = "Центр обновления",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["windows update", "обновления", "перезагрузка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-driver-updates-wu",
            Title = "Запретить Центру обновления Windows перезаписывать драйверы",
            Description = "Предотвращает автоматическую замену ваших драйверов GPU/звука на устаревшие версии из Windows Update.",
            Category = TweakCategory.System,
            Subcategory = "Центр обновления",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["драйверы", "drivers", "windows update"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", "SearchOrderConfig", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-developer-mode",
            Title = "Включить режим разработчика (Developer Mode)",
            Description = "Разрешает создание символических ссылок без прав администратора и боковую загрузку приложений.",
            Category = TweakCategory.System,
            Subcategory = "Для опытных пользователей",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["developer", "разработчик", "symlinks"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock", "AllowDevelopmentWithoutDevLicense", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-bsod-autorestart",
            Title = "Не перезагружать ПК автоматически при синем экране (BSOD)",
            Description = "Позволяет прочитать код ошибки BSOD до перезагрузки компьютера.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["bsod", "диагностика", "сбой"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\CrashControl", "AutoReboot", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-storage-sense",
            Title = "Отключить автоматический контроль памяти (Storage Sense)",
            Description = "Запрещает системе самостоятельно удалять временные файлы и очищать Корзину по расписанию.",
            Category = TweakCategory.System,
            Subcategory = "Хранилище",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["storage sense", "корзина", "очистка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy", "01", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-recycle-confirm",
            Title = "Запрашивать подтверждение перед удалением в Корзину",
            Description = "Защищает от случайного удаления важных файлов нажатием клавиши Delete.",
            Category = TweakCategory.System,
            Subcategory = "Файловая система",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["корзина", "удаление", "подтверждение"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ConfirmFileDelete", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-wpad",
            Title = "Отключить автоопределение прокси (WPAD)",
            Description = "Ускоряет открытие соединений и закрывает распространённый вектор атак подмены прокси в локальных сетях.",
            Category = TweakCategory.Network,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wpad", "proxy", "прокси", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Internet Settings\WinHttp", "DisableWpad", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-enable-tcp-ecn",
            Title = "Включить TCP ECN (снижение потерь пакетов при нагрузке)",
            Description = "Активирует Explicit Congestion Notification в сетевом стеке Windows для более стабильного пинга.",
            Category = TweakCategory.Network,
            Subcategory = "Оптимизация сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["tcp", "ecn", "пинг", "сеть"],
            Operations =
            [
                new CommandOperation(
                    "netsh int tcp set global ecncapability=enabled",
                    "netsh int tcp set global ecncapability=default",
                    "(Get-NetTCPSetting -SettingName Internet -ErrorAction SilentlyContinue).EcnCapability -eq 'Enabled'",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-remote-assistance",
            Title = "Отключить удалённого помощника Windows (Remote Assistance)",
            Description = "Запрещает входящие приглашения удалённой помощи к вашему ПК.",
            Category = TweakCategory.Security,
            Subcategory = "Удалённый доступ",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["remote assistance", "удаленный доступ", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-autorun-policy",
            Title = "Полностью заблокировать AutoRun для всех дисков",
            Description = "Запрещает автозапуск исполняемых файлов с любых носителей на уровне групповой политики.",
            Category = TweakCategory.Security,
            Subcategory = "Защита носителей",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["autorun", "usb", "вирусы", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", RegistryDataType.DWord, 255, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-reserved-storage",
            Title = "Отключить зарезервированное хранилище Windows (~7 ГБ)",
            Description = "Освобождает зарезервированное системой место под будущие обновления через DISM.",
            Category = TweakCategory.System,
            Subcategory = "Хранилище",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["reserved storage", "место", "диск", "dism"],
            Operations =
            [
                new CommandOperation(
                    "DISM /Online /Set-ReservedStorageState /State:Disabled",
                    "DISM /Online /Set-ReservedStorageState /State:Enabled",
                    "$s = Get-WindowsReservedStorageState -ErrorAction SilentlyContinue; ($null -ne $s -and $s.ReservedStorageState -eq 'Disabled')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-powershell-remotesigned",
            Title = "Разрешить локальные PowerShell-скрипты (RemoteSigned)",
            Description = "Позволяет без ошибок запускать собственные локальные .ps1 скрипты (удалённые всё ещё требуют подписи).",
            Category = TweakCategory.System,
            Subcategory = "Для опытных пользователей",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["powershell", "executionpolicy", "скрипты"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell", "ExecutionPolicy", RegistryDataType.String, "RemoteSigned", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-prtscn-snipping-tool",
            Title = "Открывать «Ножницы» по клавише PrintScreen",
            Description = "Привязывает клавишу PrintScreen к современному инструменту скриншотов Windows.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["printscreen", "скриншот", "ножницы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Keyboard", "PrintScreenKeyForSnippingEnabled", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-sync-time-pool-ntp",
            Title = "Синхронизировать системные часы с pool.ntp.org",
            Description = "Переключает сервер точного времени с time.windows.com на стабильный пул pool.ntp.org.",
            Details = "Не применяется на ПК в домене Active Directory (NT5DS). Для немедленного применения требуется перезапуск службы W32Time или ПК.",
            Category = TweakCategory.System,
            Subcategory = "Сервисы системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["ntp", "время", "часы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\W32Time\Parameters", "NtpServer", RegistryDataType.String, "pool.ntp.org,0x9", "time.windows.com,0x9")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-llmnr",
            Title = "Отключить LLMNR (защита от спуфинга в локальной сети)",
            Description = "Отключает устаревший широковещательный протокол разрешения имён LLMNR (рекомендация по безопасности).",
            Category = TweakCategory.Network,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["llmnr", "безопасность", "сеть", "спуфинг"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-enable-auto-doh",
            Title = "Включить автоматический DNS-over-HTTPS (DoH) в Windows",
            Description = "Шифрует DNS-запросы через HTTPS для поддерживаемых серверов (Cloudflare, Google, Quad9, AdGuard).",
            Category = TweakCategory.Network,
            Subcategory = "Приватность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            MinWindowsBuild = 22000,
            Tags = ["doh", "dns", "шифрование", "https"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "EnableAutoDoh", RegistryDataType.DWord, 2, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-lsa-protection",
            Title = "Включить защиту процесса LSA (RunAsPPL)",
            Description = "Защищает локальный центр безопасности lsass.exe от считывания учётных данных и инъекций кода.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["lsa", "lsass", "безопасность", "hardening"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Lsa", "RunAsPPL", RegistryDataType.DWord, 2, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-admin-shares",
            Title = "Отключить скрытые административные шары (C$, ADMIN$)",
            Description = "Закрывает автоматический сетевой доступ к системным дискам по умолчанию в домашних сетях.",
            Category = TweakCategory.Security,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["shares", "шары", "c$", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "AutoShareWks", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-script-host",
            Title = "Отключить Windows Script Host (.vbs / .js файлы)",
            Description = "Блокирует запуск устаревших сценариев WSH, часто используемых в фишинговых вложениях.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wsh", "vbs", "скрипты", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Script Host\Settings", "Enabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-menu-show-delay",
            Title = "Мгновенное открытие вложенных меню (MenuShowDelay = 0)",
            Description = "Убирает стандартную 400 мс задержку при наведении на подменю в интерфейсе Windows.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["меню", "задержка", "отклик"],
            Choices =
            [
                new TweakChoiceOption("0", "Мгновенно (0 мс)", "Instant (0 ms)"),
                new TweakChoiceOption("50", "Очень быстро (50 мс)", "Very Fast (50 ms)"),
                new TweakChoiceOption("200", "Умеренно (200 мс)", "Moderate (200 ms)"),
                new TweakChoiceOption("400", "Стандарт (400 мс)", "Default (400 ms)")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", RegistryDataType.String, "0", "400")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-crash-dump-minidump",
            Title = "Включить компактный мини-дамп при сбоях (Small Memory Dump)",
            Description = "Экономит место на SSD, сохраняя при BSOD только компактный мини-дамп 256 КБ вместо полного дампа памяти.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["bsod", "дамп", "ssd", "диагностика"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\CrashControl", "CrashDumpEnabled", RegistryDataType.DWord, 3, 7)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-utc-bios-time",
            Title = "Использовать UTC-время в BIOS (только для Dual-Boot с Linux)",
            Description = "Переключает интерпретацию часов BIOS/UEFI на UTC (RealTimeIsUniversal = 1) для совместной загрузки с Linux/macOS.",
            Details = "ВНИМАНИЕ: только для Dual-Boot! На обычном ПК с одной Windows может вызывать сдвиг часов на смещение часового пояса (например, ±4 часа) после перезагрузки, сна или перевода часов, а также сбои TLS/2FA/VPN.",
            Category = TweakCategory.System,
            Subcategory = "Сервисы системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["utc", "bios", "linux", "dual-boot", "время"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-filter-toggle-keys",
            Title = "Отключить горячие клавиши Filter Keys и Toggle Keys",
            Description = "Предотвращает случайное включение фильтрации нажатий (зажатие правого Shift на 8 сек) и звука NumLock/CapsLock.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["filter keys", "toggle keys", "клавиатура", "игры"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", RegistryDataType.String, "122", "126"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Accessibility\ToggleKeys", "Flags", RegistryDataType.String, "58", "62")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-smb-insecure-guest",
            Title = "Запретить небезопасные гостевые подключения SMB",
            Description = "Гарантирует, что Windows не будет подключаться к анонимным SMB-ресурсам без авторизации.",
            Category = TweakCategory.Security,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["smb", "гость", "безопасность", "сеть"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation", "AllowInsecureGuestAuth", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-rdp",
            Title = "Отключить входящий удалённый рабочий стол (RDP)",
            Description = "Блокирует входящие RDP-подключения на порт 3389, если вы не используете удалённый доступ к этому ПК.",
            Details = "В Windows по умолчанию RDP отключён (fDenyTSConnections = 1). Откат без бэкапа оставляет RDP отключённым.",
            Category = TweakCategory.Security,
            Subcategory = "Удалённый доступ",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["rdp", "3389", "удаленный доступ", "безопасность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-ssd-trim",
            Title = "Гарантировать включение команды TRIM для SSD",
            Description = "Убеждается, что NTFS TRIM включён (DisableDeleteNotify = 0) для долговечности и скорости SSD.",
            Details = "В современных Windows TRIM включён по умолчанию (0). Откат не должен отключать TRIM на SSD.",
            Category = TweakCategory.System,
            Subcategory = "Хранилище",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["trim", "ssd", "диск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotify", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-defender-network-protection",
            Title = "Включить сетевую защиту Microsoft Defender (Network Protection)",
            Description = "Блокирует исходящие соединения к известным фишинговым, C2 и вредоносным доменам на уровне системы.",
            Category = TweakCategory.Security,
            Subcategory = "Windows Defender",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["defender", "сеть", "защита", "фишинг"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows Defender\Windows Defender Exploit Guard\Network Protection", "EnableNetworkProtection", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-store-auto-updates",
            Title = "Отключить фоновое автообновление приложений Microsoft Store",
            Description = "Экономит трафик и диск, позволяя обновлять UWP-приложения только вручную в Store.",
            Category = TweakCategory.System,
            Subcategory = "Центр обновления",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["store", "обновления", "трафик"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", RegistryDataType.DWord, 2, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-fast-chkdsk-timeout",
            Title = "Сократить паузу перед проверкой диска Chkdsk при загрузке до 2 секунд",
            Description = "Уменьшает стандартное 10-секундное ожидание AutoChkTimeOut при проверке диска.",
            Category = TweakCategory.System,
            Subcategory = "Хранилище",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["chkdsk", "диск", "загрузка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager", "AutoChkTimeOut", RegistryDataType.DWord, 2, 8)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-ipv6-teredo-isatap",
            Title = "Отключить устаревший туннель ISATAP",
            Description = "Отключает переходный IPv6-туннельный адаптер ISATAP через netsh.",
            Category = TweakCategory.Network,
            Subcategory = "Туннели и протоколы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["isatap", "ipv6", "туннель", "сеть"],
            Operations =
            [
                new CommandOperation(
                    "netsh interface isatap set state disabled",
                    "netsh interface isatap set state default",
                    "$o = (netsh interface isatap show state 2>$null | Out-String); [bool]($o -match 'disabled|отключ|disabl')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-negative-dns-cache",
            Title = "Не кэшировать неудачные DNS-запросы (NegativeCacheTime = 0)",
            Description = "Сайты открываются сразу после появления интернета без ожидания сброса негативного DNS-кэша.",
            Category = TweakCategory.Network,
            Subcategory = "Оптимизация сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["dns", "кэш", "сеть"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "NegativeCacheTime", RegistryDataType.DWord, 0, 300)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-windows-ink-workspace",
            Title = "Отключить рабочую область Windows Ink",
            Description = "Отключает сервисную панель пера и рукописных заметок, если вы не используете стилус.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["ink", "стилус", "перо"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", "AllowWindowsInkWorkspace", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-autoplay-nonvolume",
            Title = "Отключить автозапуск устройств без файловой системы (MTP/камеры)",
            Description = "Отключает всплывающее окно автозапуска при подключении смартфонов и камер по USB.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["mtp", "телефон", "usb", "автозапуск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "NoAutoplayfornonVolume", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-bsod-dump-overwrite",
            Title = "Разрешить перезапись старого дампа BSOD при новом сбое",
            Description = "Не даёт старым дампам памяти накапливаться и занимать место на системном диске.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["bsod", "дамп", "место"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\CrashControl", "Overwrite", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-windows-sudo",
            Title = "Включить встроенный sudo для Windows (inline-режим)",
            Description = "Активирует нативную команду sudo в Windows 11 24H2+ для запуска команд с правами администратора прямо в текущем окне терминала.",
            Category = TweakCategory.System,
            Subcategory = "Для опытных пользователей",
            RiskLevel = TweakRiskLevel.Moderate,
            MinWindowsBuild = 26100,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["sudo", "терминал", "админ", "консоль", "win11"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Sudo", "Enabled", RegistryDataType.DWord, 3, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-registry-backup",
            Title = "Включить автоматический периодический бэкап реестра (RegBack)",
            Description = "Возвращает автоматическое резервное копирование системных кустов реестра в папку Windows\\System32\\config\\RegBack.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["реестр", "бэкап", "regback", "восстановление", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager", "EnablePeriodicBackup", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-process-cmdline-audit",
            Title = "Логировать командную строку при запуске процессов (Event ID 4688)",
            Description = "Добавляет полные аргументы командной строки в журнал аудита создания процессов Windows Security (стандарт CIS/STIG).",
            Category = TweakCategory.Security,
            Subcategory = "Аудит и расследование",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["аудит", "4688", "логи", "безопасность", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\Audit", "ProcessCreationIncludeCmdLine_Enabled", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-ps-scriptblock-logging",
            Title = "Включить PowerShell Script Block Logging (Event ID 4104)",
            Description = "Записывает в журнал событий расшифрованный код выполняемых скриптов PowerShell для выявления fileless-атак.",
            Category = TweakCategory.Security,
            Subcategory = "Аудит и расследование",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["powershell", "4104", "аудит", "логи", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\PowerShell\ScriptBlockLogging", "EnableScriptBlockLogging", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-wdigest-plaintext",
            Title = "Запретить кэширование паролей WDigest в открытом виде (LSASS)",
            Description = "Явно задаёт UseLogonCredential = 0, защищая память процесса lsass.exe от извлечения открытых паролей.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["wdigest", "lsass", "пароли", "безопасность", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\SecurityProviders\WDigest", "UseLogonCredential", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "net-disable-mdns",
            Title = "Отключить многоадресное разрешение имён mDNS",
            Description = "Закрывает протокол mDNS (UDP 5353), снижая риск локального спуфинга имён в дополнение к отключению LLMNR и NetBIOS.",
            Category = TweakCategory.Network,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["mdns", "dns", "спуфинг", "сеть", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "EnableMDNS", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-smb-client-signing",
            Title = "Включить обязательную цифровую подпись SMB-клиента",
            Description = "Требует подпись SMB-пакетов при подключении к сетевым ресурсам, защищая от MITM и NTLM-relay атак.",
            Details = "ВНИМАНИЕ: старые домашние NAS и роутеры без поддержки SMB Signing могут отклонять подключение, пока твик активен.",
            Category = TweakCategory.Security,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["smb", "подпись", "сеть", "mitm", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "RequireSecuritySignature", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-restrict-printer-drivers-admin",
            Title = "Запретить установку драйверов принтеров неадминистраторами",
            Description = "Ограничивает установку драйверов Point and Print только правами администратора (защита от PrintNightmare).",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["принтер", "printnightmare", "драйверы", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\PointAndPrint", "RestrictDriverInstallationToAdministrators", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-restrict-anonymous-enumeration",
            Title = "Запретить анонимное перечисление SAM и сетевых шар",
            Description = "Блокирует анонимный доступ к списку локальных учётных записей и общих сетевых папок (RestrictAnonymous = 1).",
            Category = TweakCategory.Security,
            Subcategory = "Безопасность сети",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["lsa", "sam", "анонимный", "сеть", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Lsa", "RestrictAnonymous", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Lsa", "RestrictAnonymousSAM", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-lm-hash",
            Title = "Отключить хранение устаревших LM-хэшей паролей (NoLMHash)",
            Description = "Запрещает Windows сохранять слабые хэши LAN Manager при следующей смене пароля.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["lsa", "пароли", "хэш", "безопасность", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Lsa", "NoLMHash", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-enable-rdp-nla",
            Title = "Включить проверку подлинности на уровне сети (NLA) для RDP",
            Description = "Требует аутентификацию пользователя до создания графической сессии удалённого рабочего стола.",
            Category = TweakCategory.Security,
            Subcategory = "Удалённый доступ",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["rdp", "nla", "удалённый доступ", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp", "UserAuthentication", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-rdp-password-saving",
            Title = "Запретить сохранение паролей в клиенте RDP",
            Description = "Не позволяет клиенту подключения к удалённому рабочему столу (mstsc) сохранять пароли пользователей.",
            Category = TweakCategory.Security,
            Subcategory = "Удалённый доступ",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["rdp", "пароли", "mstsc", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services", "DisablePasswordSaving", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-hide-last-username-logon",
            Title = "Скрыть имя последнего пользователя на экране входа",
            Description = "Не отображает логин предыдущего пользователя на экране блокировки — требуется вводить имя учётной записи вручную.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresSignOut,
            Tags = ["вход", "логин", "экран блокировки", "безопасность", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DontDisplayLastUserName", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sec-disable-arso-autologon",
            Title = "Отключить автологин и перезапуск сессии после обновлений (ARSO)",
            Description = "Запрещает Windows автоматически входить в учётную запись и восстанавливать открытые программы после перезагрузки от обновлений.",
            Category = TweakCategory.Security,
            Subcategory = "Защита системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["arso", "автологин", "обновления", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DisableAutoRestartSignOn", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-bsod-detailed-params",
            Title = "Отображать подробные параметры сбоя на синем экране (BSOD)",
            Description = "Выводит на экране BSOD расширенные шестнадцатеричные параметры ошибки для быстрой диагностики сбоев драйверов и ядра.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["bsod", "диагностика", "ошибки", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\CrashControl", "DisplayParameters", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-legacy-f8-boot-menu",
            Title = "Включить классическое меню загрузки F8 (Legacy Boot Menu)",
            Description = "Возвращает возможность входа в Безопасный режим и параметры загрузки по клавише F8 при старте ПК.",
            Category = TweakCategory.System,
            Subcategory = "Диагностика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["f8", "загрузка", "безопасный режим", "bcdedit", "админ"],
            Operations =
            [
                new CommandOperation(
                    ApplyCommand: "bcdedit /set \"{default}\" bootmenupolicy legacy",
                    RevertCommand: "bcdedit /set \"{default}\" bootmenupolicy standard",
                    DetectCommand: "$out = bcdedit /enum \"{default}\" 2>$null; if ($LASTEXITCODE -ne 0) { exit 1 }; if (($out | Select-String -Pattern 'bootmenupolicy' | Out-String) -match 'Legacy') { 'Legacy' } else { 'Standard' }",
                    ExpectedAppliedOutput: "Legacy",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-enable-clipboard-history",
            Title = "Включить историю буфера обмена Windows (Win + V)",
            Description = "Активирует локальную историю скопированных фрагментов текста и изображений без облачной синхронизации.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["буфер обмена", "clipboard", "win+v", "удобство"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Clipboard", "EnableClipboardHistory", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-restart-apps-logon",
            Title = "Отключить автоперезапуск приложений после перезагрузки ПК",
            Description = "Запрещает Windows автоматически заново открывать программы из предыдущей сессии после перезагрузки или выхода из системы.",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["перезагрузка", "приложения", "сессия", "автозапуск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon", "RestartApps", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "sys-disable-startup-sound",
            Title = "Отключить системный звук запуска Windows",
            Description = "Выключает мелодию приветствия Windows при загрузке компьютера (DisableStartupSound = 1).",
            Category = TweakCategory.System,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["звук", "загрузка", "старт", "тишина"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\BootAnimation", "DisableStartupSound", RegistryDataType.DWord, 1, 0)
            ]
        };
    }
}
