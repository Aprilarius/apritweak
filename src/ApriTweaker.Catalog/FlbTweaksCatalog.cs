using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Catalog;

public enum FlbSubsection
{
    PrivacyAndTelemetry,
    ExplorerAndUi,
    ContextMenu,
    PerformanceAndPower,
    SystemAndServices,
    SecurityAndApps
}

public sealed record FlbTweakEntry(
    FlbSubsection Subsection,
    string SourceFile,
    TweakDefinition Definition);

/// <summary>
/// Dedicated FLBTWEAKS catalog sourced from E:\WPI\Tweaker\flbfiles\panther,
/// cleanly separated into 6 internal subsections with full backup/revert support via ITweakEngine.
/// </summary>
public static class FlbTweaksCatalog
{
    public static IReadOnlyList<FlbTweakEntry> GetAll()
    {
        var all = new List<FlbTweakEntry>(40);
        all.AddRange(BuildPrivacyAndTelemetry());
        all.AddRange(BuildExplorerAndUi());
        all.AddRange(BuildContextMenu());
        all.AddRange(BuildPerformanceAndPower());
        all.AddRange(BuildSystemAndServices());
        all.AddRange(BuildSecurityAndApps());

        if (AppBuildInfo.IsStoreBuild)
        {
            return all.Where(e => !e.Definition.ExcludeFromStore).ToList();
        }
        return all;
    }

    private static IEnumerable<FlbTweakEntry> BuildPrivacyAndTelemetry()
    {
        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\telemetry.reg", new TweakDefinition
        {
            Id = "flb-telemetry-policies",
            Title = "Телеметрия, веб-канал активности и DiagTrack (FLB)",
            Description = "Отключает AllowTelemetry, ActivityFeed, AppCompat Inventory, DiagTrack, PerfTrack, SQMClient и запросы отзывов.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "telemetry", "diagtrack", "privacy"],
            Operations =
            [
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0, 1),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0, 1),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0, 1),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "AITEnable", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", "Disabled", 1, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", "DisableAutomaticTelemetryKeywordReporting", 1, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", "TelemetryServiceDisabled", 1, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack\TestHooks", "DisableAsimovUpload", 1, null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\PerfTrack", "Disabled", 1, null),
                RegLm(@"SOFTWARE\Microsoft\SQMClient\Windows", "CEIPEnable", 0, null)
            ]
        });

        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\telemetry.reg", new TweakDefinition
        {
            Id = "flb-telemetry-autologgers",
            Title = "Отключить WMI Autologgers телеметрии (FLB)",
            Description = "Останавливает автозапуск WMI-логгеров Diagtrack-Listener, SQMLogger, AppModel и Circular Kernel Context Logger.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "autologger", "wmi", "telemetry"],
            Operations =
            [
                RegLm(@"SYSTEM\CurrentControlSet\Control\WMI\Autologger\Circular Kernel Context Logger", "Start", 0, 1),
                RegLm(@"SYSTEM\CurrentControlSet\Control\WMI\Autologger\AutoLogger-Diagtrack-Listener", "Start", 0, 1),
                RegLm(@"SYSTEM\CurrentControlSet\Control\WMI\Autologger\AppModel", "Start", 0, 1),
                RegLm(@"SYSTEM\CurrentControlSet\Control\WMI\Autologger\SQMLogger", "Start", 0, 1)
            ]
        });

        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\telemetry.reg", new TweakDefinition
        {
            Id = "flb-cortana-websearch",
            Title = "Отключить Cortana, Bing и облачный поиск (FLB)",
            Description = "Блокирует Cortana, веб-поиск в Windows Search, индексирование съёмных дисков, Outlook и удалённые запросы.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "cortana", "search", "bing"],
            Operations =
            [
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCloudSearch", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowSearchToUseLocation", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWeb", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortanaAboveLock", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "BingSearchEnabled", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableRemovableDriveIndexing", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWebOverMeteredConnections", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchPrivacy", 3, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchSafeSearch", 3, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "PreventIndexingOutlook", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "PreventIndexOnBattery", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "PreventIndexingEmailAttachments", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "PreventRemoteQueries", 1, null)
            ]
        });

        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\telemetry.reg", new TweakDefinition
        {
            Id = "flb-ink-handwriting",
            Title = "Отключить сбор рукописного ввода и синхронизацию (FLB)",
            Description = "Запрещает сбор текста/рукописного ввода, отправку отчётов об ошибках ввода, синхронизацию и логирование InPrivate.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "ink", "handwriting", "sync"],
            Operations =
            [
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\SettingSync", "EnableBackupForWin8Apps", 0, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Internet Explorer\Safety\PrivacIE", "DisableLogging", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\TabletPC", "PreventHandwritingDataSharing", 1, null),
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\HandwritingErrorReports", "PreventHandwritingErrorReports", 1, null)
            ]
        });

        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\privacy.reg", new TweakDefinition
        {
            Id = "flb-privacy-consentstore",
            Title = "Запретить доступ UWP к датчикам и данным (17 политик ConsentStore)",
            Description = "Выставляет Value=Deny для геолокации, камеры, микрофона, контактов, почты, чатов, звонков, радио, диагностики и захвата экрана.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            Tags = ["flb", "privacy", "consentstore", "camera", "microphone", "location"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appDiagnostics", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appointments", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\cellularData", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\chat", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\contacts", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\email", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\graphicsCaptureProgrammatic", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\graphicsCaptureWithoutBorder", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\phoneCall", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\phoneCallHistory", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\radios", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userAccountInformation", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userDataTasks", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userNotificationListener", "Value", "Deny", "Allow"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam", "Value", "Deny", "Allow")
            ]
        });

        yield return new(FlbSubsection.PrivacyAndTelemetry, "firstlogon\\firstlogon.reg", new TweakDefinition
        {
            Id = "flb-privacy-advertising",
            Title = "Отключить рекламный ID, советы Microsoft и сбор ввода (HKCU)",
            Description = "Отключает AdvertisingInfo, TailoredExperiences, HttpAcceptLanguageOptOut, TIPC, Siuf (отзывы) и голосовую активацию.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "advertising", "privacy", "hkcu"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, 1),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1),
                RegCu(@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1, 0),
                RegCu(@"Software\Microsoft\Input\TIPC", "Enabled", 0, 1),
                RegCu(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, null),
                RegCu(@"Software\Microsoft\Speech_OneCore\Settings\VoiceActivation\UserPreferenceForAllApps", "AgentActivationEnabled", 0, 1)
            ]
        });
    }

    private static IEnumerable<FlbTweakEntry> BuildExplorerAndUi()
    {
        yield return new(FlbSubsection.ExplorerAndUi, "firstlogon\\firstlogon.reg", new TweakDefinition
        {
            Id = "flb-ui-fast-explorer",
            Title = "Ускорение Проводника, меню, автозагрузки и 100% JPEG (FLB)",
            Description = "AutoEndTasks=1, HungAppTimeout/WaitToKillAppTimeout=3000, MenuShowDelay=100, MouseHoverTime=100, StartupDelayInMSec=0, JPEGImportQuality=100, отключение скрытия полос прокрутки.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "explorer", "speed", "ui"],
            Operations =
            [
                RegCu(@"Control Panel\Accessibility", "DynamicScrollbars", 0, 1),
                RegCuStr(@"Control Panel\Desktop", "AutoEndTasks", "1", "0"),
                RegCuStr(@"Control Panel\Desktop", "HungAppTimeout", "3000", "5000"),
                RegCuStr(@"Control Panel\Desktop", "MenuShowDelay", "100", "400"),
                RegCuStr(@"Control Panel\Desktop", "WaitToKillAppTimeout", "3000", "20000"),
                RegCuStr(@"Control Panel\Desktop", "LowLevelHooksTimeout", "3000", null),
                RegCu(@"Control Panel\Desktop", "EnablePerProcessSystemDPI", 1, 0),
                RegCu(@"Control Panel\Desktop", "JPEGImportQuality", 100, null),
                RegCuStr(@"Control Panel\Mouse", "MouseHoverTime", "100", "400"),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0, null)
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "specialize\\hidext.cmd", new TweakDefinition
        {
            Id = "flb-ui-hidden-ext",
            Title = "Показать скрытые файлы и расширения имён файлов (FLB)",
            Description = "Включает отображение скрытых файлов (Hidden=1) и расширений для зарегистрированных типов файлов (HideFileExt=0).",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "hidden", "extensions", "explorer"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1, 2),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0, 1)
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "setupcomplete\\folders.cmd", new TweakDefinition
        {
            Id = "flb-ui-hide-thispc-folders",
            Title = "Скрыть 7 стандартных папок из «Этот компьютер» (FLB)",
            Description = "Скрывает 3D-объекты, Рабочий стол, Документы, Загрузки, Музыку, Изображения и Видео из «Этот компьютер» (64-bit и 32-bit).",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "thispc", "folders", "explorer"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{35286a68-3c57-41a1-bbb1-0eae73d76c95}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{f42ee2d3-909f-4907-8871-4c22fc0bf756}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{7d83ee9b-2244-4e70-b1f5-5393042af1e4}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{0ddd015d-b06c-45d5-8c4c-f59713854639}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{a0c69a99-21c8-4671-8703-7934162fcf1d}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{31C0DD25-9439-4F12-BF41-7FF4EDA38722}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{35286a68-3c57-41a1-bbb1-0eae73d76c95}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{f42ee2d3-909f-4907-8871-4c22fc0bf756}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{7d83ee9b-2244-4e70-b1f5-5393042af1e4}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{0ddd015d-b06c-45d5-8c4c-f59713854639}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{a0c69a99-21c8-4671-8703-7934162fcf1d}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}\PropertyBag", "ThisPCPolicy", "Hide", "Show"),
                RegLmStr32(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{31C0DD25-9439-4F12-BF41-7FF4EDA38722}\PropertyBag", "ThisPCPolicy", "Hide", "Show")
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "setupcomplete\\disableacryl.reg", new TweakDefinition
        {
            Id = "flb-ui-disable-acrylic-logon",
            Title = "Отключить акриловое размытие экрана входа (FLB)",
            Description = "Убирает эффект размытия (Acrylic) фона на экране блокировки и входа в Windows.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "acrylic", "logon", "blur"],
            Operations =
            [
                RegLm(@"SOFTWARE\Policies\Microsoft\Windows\System", "DisableAcrylicBackgroundOnLogon", 1, null)
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "setupcomplete\\setupcomplete.reg", new TweakDefinition
        {
            Id = "flb-ui-oled-taskbar",
            Title = "Повышенная прозрачность панели задач OLED (FLB)",
            Description = "Включает параметр UseOLEDTaskbarTransparency=1 для более прозрачной панели задач.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "taskbar", "transparency", "oled"],
            Operations =
            [
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "UseOLEDTaskbarTransparency", 1, null)
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "specialize\\color.cmd", new TweakDefinition
        {
            Id = "flb-ui-dwm-colors",
            Title = "Подсветка заголовков и рамок окон цветом акцента (FLB)",
            Description = "Включает ColorPrevalence=1 и задаёт фирменные цвета активных и неактивных заголовков DWM.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "dwm", "color", "titlebar"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Windows\DWM", "ColorPrevalence", 1, 0),
                RegCu(@"Software\Microsoft\Windows\DWM", "AccentColorInactive", unchecked((int)3296097910u), null),
                RegCu(@"Software\Microsoft\Windows\DWM", "ColorizationColor", unchecked((int)3288365271u), null)
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "specialize\\keyboard.cmd", new TweakDefinition
        {
            Id = "flb-ui-keyboard-ctrlshift",
            Title = "Переключение раскладки клавиатуры по Ctrl+Shift (FLB)",
            Description = "Назначает Ctrl+Shift для смены языка ввода (Language Hotkey=2, Hotkey=2, Layout Hotkey=1).",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "keyboard", "layout", "ctrl+shift"],
            Operations =
            [
                RegCuStr(@"Keyboard Layout\Toggle", "Language Hotkey", "2", "1"),
                RegCuStr(@"Keyboard Layout\Toggle", "Hotkey", "2", "1"),
                RegCuStr(@"Keyboard Layout\Toggle", "Layout Hotkey", "1", "2")
            ]
        });

        yield return new(FlbSubsection.ExplorerAndUi, "firstlogon\\firstlogon.reg", new TweakDefinition
        {
            Id = "flb-ui-disable-autoplay-history",
            Title = "Отключить автозапуск, историю документов и подсказки «Ножниц» (FLB)",
            Description = "Отключает Autoplay, Start_TrackDocs, DisplaySnipInstructions и мастер настройки Интернет-подключения.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "autoplay", "history", "snipping"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", 1, 0),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackDocs", 0, 1),
                RegCu(@"Software\Microsoft\Windows\TabletPC\Snipping Tool", "DisplaySnipInstructions", 0, 1),
                RegCu(@"Software\Microsoft\Internet Connection Wizard", "Completed", 1, 0)
            ]
        });
    }

    private static IEnumerable<FlbTweakEntry> BuildContextMenu()
    {
        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-add-bat-reg",
            Title = "Добавить в меню «Создать» файлы .bat и .reg (FLB)",
            Description = "Добавляет шаблоны создания пакетного файла Windows (.bat с @echo off) и файла реестра (.reg) в меню «Создать».",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "shellnew", "bat", "reg"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Classes\.bat\ShellNew", "Data", "@echo off", null),
                RegLmStr(@"SOFTWARE\Classes\.reg\ShellNew", "Data", "Windows Registry Editor Version 5.00", null)
            ]
        });

        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-shift-edit-notepad",
            Title = "Shift+ПКМ → «Изменить в Блокноте» для любых файлов (FLB)",
            Description = "Добавляет скрытый (при удержании Shift) пункт редактирования в Notepad для всех файлов (*).",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "notepad", "shift"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Classes\*\shell\edit", "Extended", string.Empty, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell\edit\command", string.Empty, RegistryDataType.ExpandString, @"%SystemRoot%\System32\NOTEPAD.EXE %1", null
                )
            ]
        });

        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-shift-cab-install",
            Title = "Shift+ПКМ → «Установить» для .cab пакетов (DISM) (FLB)",
            Description = "Позволяет устанавливать .cab обновления через контекстное меню при удержании Shift.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "cab", "dism"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Classes\CABFolder\Shell\RunAs", string.Empty, @"@%SystemRoot%\System32\msimsg.dll,-36", null),
                RegLmStr(@"SOFTWARE\Classes\CABFolder\Shell\RunAs", "HasLUAShield", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\CABFolder\Shell\RunAs", "Extended", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\CABFolder\Shell\RunAs\Command", string.Empty, "cmd /k dism /online /add-package /packagepath:\"%1\"", null)
            ]
        });

        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-shift-msi-extract",
            Title = "Shift+ПКМ → «Извлечь всё» для .msi установщиков (FLB)",
            Description = "Добавляет пункт распаковки содержимого .msi файлов в папку <имя>_files через msiexec /a.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "msi", "extract"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Classes\Msi.Package\shell\Extract", string.Empty, @"@%SystemRoot%\system32\shell32.dll,-37514", null),
                RegLmStr(@"SOFTWARE\Classes\Msi.Package\shell\Extract", "Extended", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\Msi.Package\shell\Extract\command", string.Empty, "msiexec /a \"%1\" /qb targetdir=\"%1_files\"", null)
            ]
        });

        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-appx-msix-assoc",
            Title = "Установка .appx / .msix / .bundle двойным щелчком (FLB)",
            Description = "Регистрирует ассоциации и команды установки пакетов .appx, .msix, .appxbundle, .msixbundle через PowerShell.",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "appx", "msix"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Classes\.appx", string.Empty, "appxfile", null),
                RegLmStr(@"SOFTWARE\Classes\appxfile\DefaultIcon", string.Empty, "imageres.dll,-174", null),
                RegLmStr(@"SOFTWARE\Classes\appxfile\Shell\RunAs", string.Empty, @"@%SystemRoot%\System32\msimsg.dll,-36", null),
                RegLmStr(@"SOFTWARE\Classes\appxfile\Shell\RunAs", "HasLUAShield", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\appxfile\Shell\RunAs\Command", string.Empty, "cmd /k powershell add-appxpackage -path '%1'", null),
                RegLmStr(@"SOFTWARE\Classes\.msix", string.Empty, "msixfile", null),
                RegLmStr(@"SOFTWARE\Classes\msixfile\DefaultIcon", string.Empty, "imageres.dll,-174", null),
                RegLmStr(@"SOFTWARE\Classes\msixfile\Shell\RunAs", string.Empty, @"@%SystemRoot%\System32\msimsg.dll,-36", null),
                RegLmStr(@"SOFTWARE\Classes\msixfile\Shell\RunAs", "HasLUAShield", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\msixfile\Shell\RunAs\Command", string.Empty, "cmd /k powershell add-appxpackage -path '%1'", null),
                RegLmStr(@"SOFTWARE\Classes\.appxbundle", string.Empty, "appxbundlefile", null),
                RegLmStr(@"SOFTWARE\Classes\appxbundlefile\DefaultIcon", string.Empty, "imageres.dll,-174", null),
                RegLmStr(@"SOFTWARE\Classes\appxbundlefile\Shell\RunAs", string.Empty, @"@%SystemRoot%\System32\msimsg.dll,-36", null),
                RegLmStr(@"SOFTWARE\Classes\appxbundlefile\Shell\RunAs", "HasLUAShield", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\appxbundlefile\Shell\RunAs\Command", string.Empty, "cmd /k powershell add-appxprovisionedpackage -online -packagepath '%1' -skiplicense", null),
                RegLmStr(@"SOFTWARE\Classes\.msixbundle", string.Empty, "msixbundlefile", null),
                RegLmStr(@"SOFTWARE\Classes\msixbundlefile\DefaultIcon", string.Empty, "imageres.dll,-174", null),
                RegLmStr(@"SOFTWARE\Classes\msixbundlefile\Shell\RunAs", string.Empty, @"@%SystemRoot%\System32\msimsg.dll,-36", null),
                RegLmStr(@"SOFTWARE\Classes\msixbundlefile\Shell\RunAs", "HasLUAShield", string.Empty, null),
                RegLmStr(@"SOFTWARE\Classes\msixbundlefile\Shell\RunAs\Command", string.Empty, "cmd /k powershell add-appxprovisionedpackage -online -packagepath '%1' -skiplicense", null)
            ]
        });

        yield return new(FlbSubsection.ContextMenu, "setupcomplete\\menu.reg", new TweakDefinition
        {
            Id = "flb-menu-hide-modern-sharing",
            Title = "Скрыть «Поделиться» (ModernSharing) из контекстного меню (FLB)",
            Description = "Блокирует ShellEx-обработчик ModernSharing через Shell Extensions\\Blocked (обратимо).",
            Category = TweakCategory.Interface,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["flb", "menu", "share", "modernsharing"],
            Operations =
            [
                RegCuStr(@"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{e2bf9676-5f8f-435c-97eb-11607a5bedf7}", "ModernSharing", null)
            ]
        });
    }

    private static IEnumerable<FlbTweakEntry> BuildPerformanceAndPower()
    {
        yield return new(FlbSubsection.PerformanceAndPower, "setupcomplete\\power.cmd", new TweakDefinition
        {
            Id = "flb-perf-high-power",
            Title = "Схема «Высокая производительность» + монитор без отключения (FLB)",
            Description = "Активирует схему scheme_min, отключает таймаут монитора от сети и выставляет минимальное состояние CPU 10%.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "power", "performance", "cpu"],
            Operations =
            [
                new CommandOperation("powercfg /setactive scheme_min && powercfg /change monitor-timeout-ac 0 && powercfg /setacvalueindex scheme_current sub_processor procthrottlemin 10", "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e"
                , UsePowerShell: false)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "setupcomplete\\hiberoff.cmd", new TweakDefinition
        {
            Id = "flb-perf-hiberoff",
            Title = "Отключить гибернацию и удалить hiberfil.sys (FLB)",
            Description = "Выполняет powercfg /h off — освобождает несколько гигабайт на системном диске SSD.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "hibernation", "ssd", "disk"],
            Operations =
            [
                new CommandOperation("powercfg /h off", "powercfg /h on"
                , UsePowerShell: false)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "setupcomplete\\svchost.cmd", new TweakDefinition
        {
            Id = "flb-perf-svchost-merge",
            Title = "Объединить процессы svchost.exe под объём ОЗУ (FLB)",
            Description = "Устанавливает SvcHostSplitThresholdInKB равным объёму ОЗУ (64 ГБ порог), сокращая число процессов svchost в Диспетчере задач.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "svchost", "ram", "memory"],
            Operations =
            [
                RegLm(@"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", 67108864, 3800000)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "specialize\\wsearch.reg", new TweakDefinition
        {
            Id = "flb-perf-wsearch-sysmain-off",
            Title = "Отключить WSearch, SysMain (Superfetch) и ReadyBoot (FLB)",
            Description = "Отключает службы индексации и предзагрузки для снижения фоновой нагрузки на SSD и CPU.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "wsearch", "sysmain", "readyboot", "ssd"],
            Operations =
            [
                new ServiceOperation("WSearch", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic),
                new ServiceOperation("SysMain", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic),
                RegLm(@"SYSTEM\CurrentControlSet\Control\WMI\Autologger\ReadyBoot", "Start", 0, 1)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "firstlogon\\firstlogon.reg", new TweakDefinition
        {
            Id = "flb-perf-gamedvr-off",
            Title = "Отключить GameDVR и фоновую запись игр (FLB)",
            Description = "Отключает AppCaptureEnabled, GameDVR_Enabled и AutoGameModeEnabled для снижения оверхеда в играх.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "gamedvr", "gaming", "fps"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, 1),
                RegCu(@"System\GameConfigStore", "GameDVR_Enabled", 0, 1),
                RegCu(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 0, 1)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "specialize\\meltdown.reg", new TweakDefinition
        {
            Id = "flb-perf-meltdown-off",
            Title = "Отключить патчи Spectre / Meltdown (максимум CPU) (FLB)",
            Description = "Задаёт FeatureSettingsOverride=0x02000003. Даёт прирост I/O и CPU на старых процессорах, но снижает защиту от атак по сторонним каналам.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            ExcludeFromStore = true,
            Tags = ["flb", "meltdown", "spectre", "cpu", "advanced"],
            Operations =
            [
                RegLm(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverride", 0x02000003, null),
                RegLm(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverrideMask", 0x02000003, null)
            ]
        });

        yield return new(FlbSubsection.PerformanceAndPower, "specialize\\pagefileoff.reg", new TweakDefinition
        {
            Id = "flb-perf-pagefile-off",
            Title = "Отключить файл подкачки pagefile.sys (FLB)",
            Description = "Очищает параметр PagingFiles. Рекомендуется ТОЛЬКО при наличии 16+ ГБ ОЗУ; при нехватке памяти приложения могут закрываться.",
            Category = TweakCategory.Performance,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "pagefile", "ram", "ssd"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "PagingFiles", RegistryDataType.MultiString, Array.Empty<string>(), new[] { @"?:\pagefile.sys" })
            ]
        });
    }

    private static IEnumerable<FlbTweakEntry> BuildSystemAndServices()
    {
        yield return new(FlbSubsection.SystemAndServices, "setupcomplete\\driveroff.reg", new TweakDefinition
        {
            Id = "flb-sys-driver-search-off",
            Title = "Отключить автопоиск драйверов и метаданных устройств (FLB)",
            Description = "Запрещает Windows автоматически скачивать драйверы (SearchOrderConfig=0) и значки устройств из сети (PreventDeviceMetadataFromNetwork=1).",
            Category = TweakCategory.System,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "drivers", "update", "metadata"],
            Operations =
            [
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", "SearchOrderConfig", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", "PreventDeviceMetadataFromNetwork", 1, 0)
            ]
        });

        yield return new(FlbSubsection.SystemAndServices, "setupcomplete\\setupcomplete.reg", new TweakDefinition
        {
            Id = "flb-sys-store-do-off",
            Title = "Отключить автообновление Store и P2P Delivery Optimization (FLB)",
            Description = "Запрещает автоматическую загрузку обновлений UWP-приложений и раздачу обновлений Windows другим ПК по P2P.",
            Category = TweakCategory.System,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "store", "delivery", "p2p"],
            Operations =
            [
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsStore\WindowsUpdate", "AutoDownload", 2, 4),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DownloadMode_BackCompat", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DODownloadMode", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Settings", "DownloadMode", 0, 1),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\DeliveryOptimization", "SystemSettingsDownLoadMode", 1, 3)
            ]
        });

        yield return new(FlbSubsection.SystemAndServices, "setupcomplete\\setupcomplete.reg", new TweakDefinition
        {
            Id = "flb-sys-powershell-remotesigned",
            Title = "PowerShell RemoteSigned + Sideloading + запрет SmartGlass (FLB)",
            Description = "Включает выполнение локальных PS1-скриптов (RemoteSigned), установку приложений из любых источников и отключает SmartGlass.",
            Category = TweakCategory.System,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "powershell", "sideload", "smartglass"],
            Operations =
            [
                RegLmStr(@"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell", "ExecutionPolicy", "RemoteSigned", "Restricted"),
                RegLmStr(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "AicEnabled", "Anywhere", null),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\SmartGlass", "UserAuthPolicy", 0, 1)
            ]
        });

        yield return new(FlbSubsection.SystemAndServices, "specialize\\specialize.reg", new TweakDefinition
        {
            Id = "flb-sys-services-cleanup",
            Title = "Отключить PcaSvc, dmwappushservice, автообновление карт и VHD-расширение (FLB)",
            Description = "Отключает службу помощника совместимости (PcaSvc), WAP Push (dmwappushservice), автообновление карт и полное расширение VHD при монтировании.",
            Category = TweakCategory.Services,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "services", "pcasvc", "maps", "vhd"],
            Operations =
            [
                new ServiceOperation("PcaSvc", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual),
                new ServiceOperation("dmwappushservice", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual),
                RegLm(@"SYSTEM\Maps", "AutoUpdateEnabled", 0, 1),
                RegLm(@"SYSTEM\CurrentControlSet\Services\FsDepends\Parameters", "VirtualDiskExpandOnMount", 4, null)
            ]
        });

        yield return new(FlbSubsection.SystemAndServices, "specialize\\specialize.reg", new TweakDefinition
        {
            Id = "flb-sys-smb-guest",
            Title = "Разрешить гостевой вход в сетевые папки SMB (FLB)",
            Description = "Включает AllowInsecureGuestAuth=1 для доступа к NAS/роутерам и общим папкам без пароля в локальной сети.",
            Category = TweakCategory.Network,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            Tags = ["flb", "smb", "network", "guest", "nas"],
            Operations =
            [
                RegLm(@"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "AllowInsecureGuestAuth", 1, 0)
            ]
        });

        yield return new(FlbSubsection.SystemAndServices, "specialize\\temp.cmd", new TweakDefinition
        {
            Id = "flb-sys-temp-root",
            Title = "Перенести системные и пользовательские TEMP / TMP в C:\\Temp (FLB)",
            Description = "Направляет переменные среды TEMP и TMP (HKLM и HKCU) в единую папку %SystemDrive%\\Temp для удобства очистки.",
            Category = TweakCategory.System,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            Tags = ["flb", "temp", "tmp", "environment"],
            Operations =
            [
                new CommandOperation("if not exist \"%SystemDrive%\\Temp\" mkdir \"%SystemDrive%\\Temp\"", "ver >nul", UsePowerShell: false),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "TEMP", RegistryDataType.ExpandString, @"%SystemDrive%\Temp", @"%SystemRoot%\TEMP"
                ),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "TMP", RegistryDataType.ExpandString, @"%SystemDrive%\Temp", @"%SystemRoot%\TEMP"
                ),
                new RegistryOperation(RegistryHiveKind.CurrentUser, "Environment", "TEMP", RegistryDataType.ExpandString, @"%SystemDrive%\Temp", @"%USERPROFILE%\AppData\Local\Temp"
                ),
                new RegistryOperation(RegistryHiveKind.CurrentUser, "Environment", "TMP", RegistryDataType.ExpandString, @"%SystemDrive%\Temp", @"%USERPROFILE%\AppData\Local\Temp"
                )
            ]
        });
    }

    private static IEnumerable<FlbTweakEntry> BuildSecurityAndApps()
    {
        yield return new(FlbSubsection.SecurityAndApps, "specialize\\uacoff.reg", new TweakDefinition
        {
            Id = "flb-sec-uac-off",
            Title = "Полное отключение UAC (контроль учётных записей) (FLB)",
            Description = "Отключает EnableLUA, ConsentPromptBehaviorAdmin, PromptOnSecureDesktop и виртуализацию. ВНИМАНИЕ: снижает защиту ОС и может ломать UWP-приложения!",
            Category = TweakCategory.Security,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresRestart,
            ExcludeFromStore = true,
            Tags = ["flb", "uac", "security", "advanced"],
            Operations =
            [
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "ConsentPromptBehaviorAdmin", 0, 5),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableInstallerDetection", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableVirtualization", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "PromptOnSecureDesktop", 0, 1),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "ValidateAdminCodeSignatures", 0, 0),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "FilterAdministratorToken", 0, 0)
            ]
        });

        yield return new(FlbSubsection.SecurityAndApps, "setupcomplete\\firewalloff.cmd", new TweakDefinition
        {
            Id = "flb-sec-firewall-off",
            Title = "Отключить Брандмауэр Windows для всех профилей (FLB)",
            Description = "Отключает Windows Firewall (Domain/Private/Public) и уведомления Центра безопасности. ВНИМАНИЕ: используйте только при наличии стороннего фаервола!",
            Category = TweakCategory.Security,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Advanced,
            ExcludeFromStore = true,
            Tags = ["flb", "firewall", "security", "advanced"],
            Operations =
            [
                new CommandOperation("netsh advfirewall set allprofiles state off", "netsh advfirewall set allprofiles state on"
                , UsePowerShell: false),
                RegLm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance", "Enabled", 0, 1)
            ]
        });

        yield return new(FlbSubsection.SecurityAndApps, "firstlogon\\wmp.reg", new TweakDefinition
        {
            Id = "flb-app-wmp-tweaks",
            Title = "Оптимизация Windows Media Player (без телеметрии и мастера) (FLB)",
            Description = "Отключает мастер первого запуска WMP, UsageTracking, SendUserGUID, историю открытых файлов (MRU), авто-загрузку метаданных и DRM.",
            Category = TweakCategory.Privacy,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "wmp", "mediaplayer", "privacy"],
            Operations =
            [
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "AcceptedPrivacyStatement", 1, 0),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "FirstRun", 0, 1),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "DisableLicenseRefresh", 1, 0),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "MetadataRetrieval", 0, 1),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "SilentAcquisition", 0, 1),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "DisableMRU", 1, 0),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "UsageTracking", 0, 1),
                RegCuStr(@"Software\Microsoft\MediaPlayer\Preferences", "AskMeAgain", "No", "Yes"),
                RegCu(@"Software\Microsoft\MediaPlayer\Preferences", "StartInMediaGuide", 0, 1)
            ]
        });

        yield return new(FlbSubsection.SecurityAndApps, "firstlogon\\iexplorer.reg", new TweakDefinition
        {
            Id = "flb-app-ie-tweaks",
            Title = "Оптимизация Internet Explorer и сетевых зон (FLB)",
            Description = "Отключает мастер первого запуска IE, рекомендуемые сайты, предупреждения закрытия вкладок и зон безопасности.",
            Category = TweakCategory.System,
            Subcategory = "FLBTWEAKS",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["flb", "ie", "internet", "zones"],
            Operations =
            [
                RegCu(@"Software\Microsoft\Internet Explorer\Main", "DisableFirstRunCustomize", 1, 0),
                RegCu(@"Software\Microsoft\Internet Explorer\Main", "RunOnceComplete", 1, 0),
                RegCu(@"Software\Microsoft\Internet Explorer\Main", "RunOnceHasShown", 1, 0),
                RegCu(@"Software\Microsoft\Internet Explorer\Suggested Sites", "Enabled", 0, 1),
                RegCu(@"Software\Microsoft\Internet Explorer\TabbedBrowsing", "WarnOnClose", 0, 1),
                RegCu(@"Software\Microsoft\Internet Explorer\TabbedBrowsing", "OpenInForeground", 1, 0),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", "WarnonZoneCrossing", 0, 1),
                RegCu(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings\Zones\3", "1601", 0, 1)
            ]
        });
    }

    private static RegistryOperation RegLm(string subKey, string valueName, int applied, int? def) => new(RegistryHiveKind.LocalMachine, subKey, valueName, RegistryDataType.DWord, applied, def);

    private static RegistryOperation RegCu(string subKey, string valueName, int applied, int? def) => new(RegistryHiveKind.CurrentUser, subKey, valueName, RegistryDataType.DWord, applied, def);

    private static RegistryOperation RegLmStr(string subKey, string valueName, string applied, string? def) => new(RegistryHiveKind.LocalMachine, subKey, valueName, RegistryDataType.String, applied, def);

    private static RegistryOperation RegLmStr32(string subKey, string valueName, string applied, string? def) => new(RegistryHiveKind.LocalMachine, subKey, valueName, RegistryDataType.String, applied, def, RegistryBitness.Registry32);

    private static RegistryOperation RegCuStr(string subKey, string valueName, string applied, string? def) => new(RegistryHiveKind.CurrentUser, subKey, valueName, RegistryDataType.String, applied, def);
}
