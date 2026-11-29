using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog;

public static class ToolboxCatalog
{
    public static IReadOnlyList<DnsProviderInfo> GetDnsProviders(string languageCode = "ru") =>
        RawDnsProviders.Select(d => CatalogLocalization.LocalizeDns(d, languageCode)).ToList();

    private static readonly IReadOnlyList<DnsProviderInfo> RawDnsProviders =
    [
        new DnsProviderInfo("cloudflare", "Cloudflare (1.1.1.1)", "Сверхбыстрый публичный DNS с фокусом на приватность.", "1.1.1.1", "1.0.0.1", "2606:4700:4700::1111", "2606:4700:4700::1001", false),
        new DnsProviderInfo("cloudflare-sec", "Cloudflare Malware Block", "Cloudflare с автоматической блокировкой вредоносных доменов.", "1.1.1.2", "1.0.0.2", "2606:4700:4700::1112", "2606:4700:4700::1002", true),
        new DnsProviderInfo("google", "Google Public DNS", "Надёжный глобальный DNS от Google.", "8.8.8.8", "8.8.4.4", "2001:4860:4860::8888", "2001:4860:4860::8844", false),
        new DnsProviderInfo("quad9", "Quad9 Security", "DNS с защитой от фишинга и вредоносных сайтов.", "9.9.9.9", "149.112.112.112", "2620:fe::fe", "2620:fe::9", true),
        new DnsProviderInfo("adguard", "AdGuard DNS", "Блокирует рекламу, трекеры и фишинг на уровне DNS.", "94.140.14.14", "94.140.15.15", "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff", true),
        new DnsProviderInfo("cleanbrowsing", "CleanBrowsing Security", "Быстрый DNS с фильтром вредоносных угроз.", "185.228.168.9", "185.228.169.9", "2a0d:2a00:1::2", "2a0d:2a00:2::2", true)
    ];

    public static IReadOnlyList<WindowsFeatureInfo> GetOptionalFeatures(string languageCode = "ru") =>
        RawOptionalFeatures.Select(f => CatalogLocalization.LocalizeFeature(f, languageCode)).ToList();

    private static readonly IReadOnlyList<WindowsFeatureInfo> RawOptionalFeatures =
    [
        new WindowsFeatureInfo("Microsoft-Windows-Subsystem-Linux", "Подсистема Windows для Linux (WSL)", "Позволяет запускать Linux-окружения и инструменты нативно в Windows.", false, true),
        new WindowsFeatureInfo("VirtualMachinePlatform", "Платформа виртуальных машин", "Требуется для работы WSL2 и современной виртуализации.", false, true),
        new WindowsFeatureInfo("Microsoft-Hyper-V-All", "Hyper-V (Все компоненты)", "Встроенный гипервизор Windows для виртуальных машин.", false, true),
        new WindowsFeatureInfo("Containers-DisposableClientVM", "Песочница Windows (Sandbox)", "Изолированная одноразовая среда рабочего стола для безопасного теста программ.", false, true),
        new WindowsFeatureInfo("NetFx3", ".NET Framework 3.5 (включая 2.0 и 3.0)", "Требуется для запуска многих старых программ и игр.", false, false),
        new WindowsFeatureInfo("TelnetClient", "Клиент Telnet", "Консольный клиент для диагностики сетевых портов и сервисов.", false, false),
        new WindowsFeatureInfo("Containers", "Контейнеры Windows", "Поддержка контейнеризации приложений в Windows.", false, true)
    ];

    public static IReadOnlyList<WingetAppInfo> GetEssentialWingetApps(string languageCode = "ru") =>
        RawWingetApps.Select(w => CatalogLocalization.LocalizeWinget(w, languageCode)).ToList();

    private static readonly IReadOnlyList<WingetAppInfo> RawWingetApps =
    [
        new WingetAppInfo("7zip.7zip", "7-Zip", "Архиваторы", "Быстрый бесплатный архиватор с поддержкой 7z, ZIP, RAR."),
        new WingetAppInfo("voidtools.Everything", "Everything", "Утилиты", "Мгновенный поиск файлов по всему диску в реальном времени."),
        new WingetAppInfo("Microsoft.PowerToys", "Microsoft PowerToys", "Утилиты", "Набор мощных инструментов для продуктивности Windows."),
        new WingetAppInfo("VideoLAN.VLC", "VLC Media Player", "Медиа", "Универсальный видео- и аудиоплеер."),
        new WingetAppInfo("Notepad++.Notepad++", "Notepad++", "Редакторы", "Лёгкий и быстрый текстовый/код-редактор."),
        new WingetAppInfo("ShareX.ShareX", "ShareX", "Утилиты", "Мощный инструмент для скриншотов и записи экрана."),
        new WingetAppInfo("Mozilla.Firefox", "Mozilla Firefox", "Браузеры", "Независимый браузер с акцентом на приватность."),
        new WingetAppInfo("Brave.Brave", "Brave Browser", "Браузеры", "Быстрый Chromium-браузер со встроенной блокировкой рекламы."),
        new WingetAppInfo("Git.Git", "Git", "Разработка", "Система контроля версий Git + Git Bash."),
        new WingetAppInfo("Microsoft.VisualStudioCode", "Visual Studio Code", "Разработка", "Популярный редактор кода и IDE."),
        new WingetAppInfo("AntibodySoftware.WizTree", "WizTree", "Утилиты", "Сверхбыстрый анализатор занятого места на дисках."),
        new WingetAppInfo("CPUID.CPU-Z", "CPU-Z", "Диагностика", "Детальная информация о процессоре, памяти и материнской плате."),
        new WingetAppInfo("REALiX.HWiNFO", "HWiNFO", "Диагностика", "Подробный мониторинг датчиков, температур и железа."),
        new WingetAppInfo("CrystalDewWorld.CrystalDiskInfo", "CrystalDiskInfo", "Диагностика", "Мониторинг здоровья S.M.A.R.T. и температуры SSD/HDD."),
        new WingetAppInfo("Telegram.TelegramDesktop", "Telegram Desktop", "Общение", "Быстрый и лёгкий мессенджер."),
        new WingetAppInfo("Discord.Discord", "Discord", "Общение", "Голосовые каналы и чаты для команд и игр."),
        new WingetAppInfo("qBittorrent.qBittorrent", "qBittorrent", "Сеть", "Открытый и лёгкий торрент-клиент без рекламы."),
        new WingetAppInfo("Obsidian.Obsidian", "Obsidian", "Заметки", "Локальная база знаний в Markdown."),
        new WingetAppInfo("BleachBit.BleachBit", "BleachBit", "Очистка", "Открытый инструмент глубокой очистки кэша и временных файлов."),
        new WingetAppInfo("mRemoteNG.mRemoteNG", "mRemoteNG", "Сеть", "Открытый менеджер удалённых подключений (RDP, VNC, SSH)."),
        new WingetAppInfo("Valve.Steam", "Steam", "Игры", "Клиент цифровой дистрибуции игр Valve Steam."),
        // Browsers
        new WingetAppInfo("Google.Chrome", "Google Chrome", "Браузеры", "Популярный быстрый веб-браузер от Google."),
        new WingetAppInfo("Zen-Team.Zen-Browser", "Zen Browser", "Браузеры", "Минималистичный быстрый браузер на движке Firefox с акцентом на приватность."),
        new WingetAppInfo("Vivaldi.Vivaldi", "Vivaldi Browser", "Браузеры", "Гибко настраиваемый браузер для продвинутых пользователей."),
        new WingetAppInfo("LibreWolf.LibreWolf", "LibreWolf", "Браузеры", "Максимально приватная сборка Firefox без телеметрии."),
        new WingetAppInfo("TorProject.TorBrowser", "Tor Browser", "Браузеры", "Браузер для анонимного веб-сёрфинга через сеть Tor."),
        // Runtimes & Libraries
        new WingetAppInfo("Microsoft.VCRedist.2015+.x64", "Visual C++ 2015-2022 (x64)", "Runtimes", "Обязательный пакет системных библиотек C++ для игр и программ."),
        new WingetAppInfo("Microsoft.VCRedist.2015+.x86", "Visual C++ 2015-2022 (x86)", "Runtimes", "32-битный набор библиотек Visual C++ для совместимости со старым ПО."),
        new WingetAppInfo("Microsoft.DotNet.DesktopRuntime.8", ".NET 8 Desktop Runtime", "Runtimes", "Среда выполнения .NET 8 для современных WPF и WinForms приложений."),
        new WingetAppInfo("Microsoft.DotNet.DesktopRuntime.10", ".NET 10 Desktop Runtime", "Runtimes", "Среда выполнения .NET 10 для настольных Windows-приложений."),
        new WingetAppInfo("Microsoft.DirectX", "DirectX End-User Runtime", "Runtimes", "Классические компоненты DirectX 9/10/11 для запуска старых игр."),
        new WingetAppInfo("EclipseAdoptium.Temurin.21.JDK", "Eclipse Temurin JDK 21", "Runtimes", "Открытая сборка Java 21 LTS без лишнего софта."),
        // Archivers & Files
        new WingetAppInfo("M2Team.NanaZip", "NanaZip", "Архиваторы", "Современный форк 7-Zip с поддержкой контекстного меню Windows 11."),
        new WingetAppInfo("RARLab.WinRAR", "WinRAR", "Архиваторы", "Классический архиватор с полной поддержкой RAR и ZIP."),
        new WingetAppInfo("voidtools.Everything.Cli", "Everything CLI (es.exe)", "Утилиты", "Консольный мгновенный поиск файлов Everything."),
        new WingetAppInfo("FilesCommunity.Files", "Files App", "Утилиты", "Современный альтернативный файловый менеджер со вкладками для Windows."),
        new WingetAppInfo("Flow-Launcher.Flow-Launcher", "Flow Launcher", "Утилиты", "Моментальный лаунчер программ и файлов по горячей клавише."),
        new WingetAppInfo("Rufus.Rufus", "Rufus", "Утилиты", "Быстрое создание загрузочных USB-флешек Windows и Linux."),
        new WingetAppInfo("Ventoy.Ventoy", "Ventoy", "Утилиты", "Мультизагрузочная флешка — просто копируйте ISO-образы на диск."),
        new WingetAppInfo("CodeSector.TeraCopy", "TeraCopy", "Утилиты", "Надёжное ускоренное копирование больших массивов файлов с проверкой хэша."),
        new WingetAppInfo("QL-Win.QuickLook", "QuickLook", "Утилиты", "Быстрый предпросмотр файлов по клавише Пробел как в macOS."),
        new WingetAppInfo("WinDirStat.WinDirStat", "WinDirStat", "Утилиты", "Визуальная карта занятого места на дисках."),
        new WingetAppInfo("Tonec.InternetDownloadManager", "Internet Download Manager", "Сеть", "Мощный многопоточный менеджер загрузок файлов."),
        // Development
        new WingetAppInfo("Microsoft.WindowsTerminal", "Windows Terminal", "Разработка", "Современный быстрый терминал с вкладками для PowerShell, CMD и WSL."),
        new WingetAppInfo("Microsoft.PowerShell", "PowerShell 7", "Разработка", "Актуальная кроссплатформенная версия PowerShell."),
        new WingetAppInfo("Python.Python.3.12", "Python 3.12", "Разработка", "Язык программирования Python и менеджер пакетов pip."),
        new WingetAppInfo("OpenJS.NodeJS.LTS", "Node.js LTS", "Разработка", "Стабильная серверная среда выполнения JavaScript и npm."),
        new WingetAppInfo("Docker.DockerDesktop", "Docker Desktop", "Разработка", "Платформа контейнеризации с поддержкой WSL2."),
        new WingetAppInfo("GitHub.cli", "GitHub CLI", "Разработка", "Официальная утилита для работы с GitHub из терминала."),
        new WingetAppInfo("JetBrains.Toolbox", "JetBrains Toolbox", "Разработка", "Менеджер установки и обновления IDE JetBrains (Rider, IntelliJ, PyCharm)."),
        new WingetAppInfo("SublimeHQ.SublimeText.4", "Sublime Text 4", "Редакторы", "Сверхлёгкий и отзывчивый текстовый редактор для кода."),
        new WingetAppInfo("Postman.Postman", "Postman", "Разработка", "Клиент тестирования HTTP/REST API и коллекций запросов."),
        new WingetAppInfo("DBeaver.DBeaver.Community", "DBeaver Community", "Разработка", "Универсальный SQL-клиент для PostgreSQL, MySQL, SQLite и других БД."),
        // Diagnostics & Hardware
        new WingetAppInfo("TechPowerUp.GPU-Z", "GPU-Z", "Диагностика", "Точная информация и мониторинг датчиков видеокарты."),
        new WingetAppInfo("OCBase.OCCT.Personal", "OCCT", "Диагностика", "Комплексный стресс-тест стабильности CPU, GPU, RAM и блока питания."),
        new WingetAppInfo("CrystalDewWorld.CrystalDiskMark", "CrystalDiskMark", "Диагностика", "Эталонный бенчмарк скорости чтения и записи SSD/HDD."),
        new WingetAppInfo("Guru3D.Afterburner", "MSI Afterburner", "Диагностика", "Разгон, андервольтинг и оверлей FPS (RivaTuner) для видеокарт."),
        new WingetAppInfo("Wagnardsoft.DisplayDriverUninstaller", "Display Driver Uninstaller (DDU)", "Диагностика", "Чистое удаление видеодрайверов NVIDIA/AMD/Intel перед переустановкой."),
        new WingetAppInfo("Microsoft.Sysinternals.ProcessExplorer", "Process Explorer", "Диагностика", "Продвинутый диспетчер процессов, дескрипторов и DLL от Microsoft Sysinternals."),
        new WingetAppInfo("Microsoft.Sysinternals.Autoruns", "Sysinternals Autoruns", "Диагностика", "Полный аудит всех точек автозапуска, служб и задач планировщика Windows."),
        new WingetAppInfo("Piriform.Speccy", "Speccy", "Диагностика", "Быстрая сводка по компонентам и температурам ПК."),
        new WingetAppInfo("Rem0o.FanControl", "Fan Control", "Утилиты", "Продвинутое управление кривыми вентиляторов корпуса и видеокарты."),
        // Media & Graphics
        new WingetAppInfo("clsid2.mpc-hc", "MPC-HC (K-Lite fork)", "Медиа", "Лёгкий и быстрый видеоплеер с аппаратным ускорением."),
        new WingetAppInfo("mpv.net", "mpv.net", "Медиа", "Минималистичный качественный плеер на базе ядра mpv."),
        new WingetAppInfo("OBSProject.OBSStudio", "OBS Studio", "Медиа", "Стандарт для записи экрана, захвата игр и стриминга."),
        new WingetAppInfo("Spotify.Spotify", "Spotify", "Медиа", "Клиент потокового прослушивания музыки Spotify."),
        new WingetAppInfo("Audacity.Audacity", "Audacity", "Медиа", "Открытый многодорожечный аудиоредактор."),
        new WingetAppInfo("HandBrake.HandBrake", "HandBrake", "Медиа", "Быстрый открытый видеоконвертер и сжатие видео."),
        new WingetAppInfo("FxSound.FxSound", "FxSound", "Медиа", "Системный эквалайзер и улучшение звука."),
        new WingetAppInfo("dotPDN.PaintDotNet", "Paint.NET", "Графика", "Быстрый и удобный растровый графический редактор."),
        new WingetAppInfo("GIMP.GIMP", "GIMP", "Графика", "Мощный бесплатный редактор изображений."),
        new WingetAppInfo("BlenderFoundation.Blender", "Blender", "Графика", "Профессиональный открытый пакет 3D-моделирования и рендеринга."),
        new WingetAppInfo("IrfanSkiljan.IrfanView", "IrfanView", "Графика", "Мгновенный просмотрщик изображений и пакетная конвертация."),
        new WingetAppInfo("DuongDieuPhap.ImageGlass", "ImageGlass", "Графика", "Современный минималистичный просмотрщик картинок для Windows 11."),
        // Gaming Platforms & Tools
        new WingetAppInfo("EpicGames.EpicGamesLauncher", "Epic Games Launcher", "Игры", "Клиент магазина Epic Games и бесплатных раздач."),
        new WingetAppInfo("GOG.Galaxy", "GOG Galaxy", "Игры", "Лаунчер игр без DRM от CD Projekt."),
        new WingetAppInfo("Playnite.Playnite", "Playnite", "Игры", "Открытый единый каталог и лаунчер для всей игровой библиотеки."),
        new WingetAppInfo("HeroicGamesLauncher.HeroicGamesLauncher", "Heroic Games Launcher", "Игры", "Лёгкий открытый лаунчер для Epic, GOG и Amazon Games."),
        new WingetAppInfo("PrismLauncher.PrismLauncher", "Prism Launcher", "Игры", "Продвинутый открытый лаунчер с поддержкой модов."),
        new WingetAppInfo("MoonlightGameStreamingProject.Moonlight", "Moonlight", "Игры", "Стриминг игр в 4K с низкой задержкой через Sunshine/GameStream."),
        new WingetAppInfo("LizardByte.Sunshine", "Sunshine", "Игры", "Открытый сервер низколатентного стриминга рабочего стола и игр."),
        // Network & Security
        new WingetAppInfo("WireGuard.WireGuard", "WireGuard VPN", "Сеть", "Быстрый современный VPN-туннель с минимальным оверхедом."),
        new WingetAppInfo("Tailscale.Tailscale", "Tailscale", "Сеть", "Простая защищённая mesh-сеть поверх WireGuard."),
        new WingetAppInfo("WiresharkFoundation.Wireshark", "Wireshark", "Сеть", "Анализатор сетевого трафика и пакетов."),
        new WingetAppInfo("PuTTY.PuTTY", "PuTTY", "Сеть", "Классический лёгкий SSH/Telnet-клиент."),
        new WingetAppInfo("WinSCP.WinSCP", "WinSCP", "Сеть", "Удобный двухпанельный SFTP/FTP/SCP-клиент."),
        new WingetAppInfo("KeePassXCTeam.KeePassXC", "KeePassXC", "Безопасность", "Локальный открытый менеджер паролей без облака."),
        new WingetAppInfo("Bitwarden.Bitwarden", "Bitwarden", "Безопасность", "Открытый менеджер паролей с end-to-end шифрованием."),
        new WingetAppInfo("Proton.ProtonVPN", "Proton VPN", "Безопасность", "Приватный VPN-клиент с открытым исходным кодом."),
        new WingetAppInfo("GnuPG.Gpg4win", "Gpg4win (Kleopatra)", "Безопасность", "Шифрование файлов и проверка цифровых подписей OpenPGP."),
        // Productivity, Communication, Editors & Notes
        new WingetAppInfo("Mozilla.Thunderbird", "Mozilla Thunderbird", "Общение", "Надёжный локальный почтовый клиент."),
        new WingetAppInfo("Betterbird.Betterbird", "Betterbird", "Общение", "Улучшенный быстрый форк почтового клиента Thunderbird."),
        new WingetAppInfo("TheDocumentFoundation.LibreOffice", "LibreOffice", "Редакторы", "Полноценный бесплатный офисный пакет (Writer, Calc, Impress)."),
        new WingetAppInfo("ONLYOFFICE.DesktopEditors", "ONLYOFFICE Desktop", "Редакторы", "Офисный пакет с высокой совместимостью форматов DOCX/XLSX."),
        new WingetAppInfo("SumatraPDF.SumatraPDF", "SumatraPDF", "Редакторы", "Молниеносный лёгкий просмотрщик PDF, DjVu, EPUB и FB2."),
        new WingetAppInfo("Notion.Notion", "Notion", "Заметки", "Рабочее пространство для заметок, баз знаний и проектов."),
        new WingetAppInfo("AnyAssociation.Anytype", "Anytype", "Заметки", "Локально-приватная база знаний с шифрованием."),
        new WingetAppInfo("LocalSend.LocalSend", "LocalSend", "Сеть", "Быстрая передача файлов по локальной Wi-Fi сети между ПК и телефонами."),
        new WingetAppInfo("ZeroTier.ZeroTierOne", "ZeroTier One", "Сеть", "Виртуальная локальная сеть для игр и удалённого доступа."),
        new WingetAppInfo("GeekUninstaller.GeekUninstaller", "Geek Uninstaller", "Очистка", "Лёгкий портативный деинсталлятор с очисткой следов в реестре."),
        new WingetAppInfo("Klocman.BulkCrapUninstaller", "Bulk Crap Uninstaller", "Очистка", "Открытый массовый деинсталлятор программ с чисткой хвостов."),
        new WingetAppInfo("Microsoft.Sysinternals.Suite", "Sysinternals Suite", "Утилиты", "Полный набор диагностических утилит Microsoft Sysinternals."),
        new WingetAppInfo("File-New-Project.EarTrumpet", "EarTrumpet", "Утилиты", "Удобный микшер громкости для каждого приложения в трее Windows."),
        new WingetAppInfo("xanderfrangos.twinkletray", "Twinkle Tray", "Утилиты", "Управление яркостью внешних мониторов прямо из трея через DDC/CI.")
    ];
}
