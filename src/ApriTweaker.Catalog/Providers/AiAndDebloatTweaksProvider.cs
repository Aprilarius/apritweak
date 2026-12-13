using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class AiAndDebloatTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        yield return new TweakDefinition
        {
            Id = "ai-disable-copilot",
            Title = "Отключить Windows Copilot",
            Description = "Полностью отключает встроенный AI-ассистент Windows Copilot и скрывает его кнопку с панели задач.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Windows AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["copilot", "ai", "копилот"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-recall",
            Title = "Отключить Windows Recall (AI-снимки экрана)",
            Description = "Блокирует функцию Windows Recall (AICapture/Snapshots) на уровне системных политик.",
            Details = "Политика HKLM\\...\\WindowsAI действует в редакциях Pro/Enterprise/Education; в Home рекомендуется также удаление компонента через DISM/Features.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Windows AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            MinWindowsBuild = 22631,
            Tags = ["recall", "ai", "snapshots", "скриншоты"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-click-to-do",
            Title = "Отключить Click to Do (AI-действия на экране)",
            Description = "Отключает оверлей Click to Do в Windows 11 24H2+.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Windows AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 26100,
            Tags = ["click to do", "ai", "24h2"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\Shell\ClickToDo", "DisableClickToDo", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-edge-ai",
            Title = "Отключить AI-функции и боковую панель Copilot в Microsoft Edge",
            Description = "Отключает HubsSidebar, Copilot, AI-подсказки и Compose в браузере Edge.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Встроенные приложения AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "ai", "sidebar", "copilot"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "CopilotCDPPageContext", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "ComposeInlineEnabled", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-edge-bloat",
            Title = "Убрать рекламу, шопинг и рекомендации в Microsoft Edge",
            Description = "Отключает Edge Shopping Assistant, промо-баннеры, Startup Boost и фоновый режим Edge.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Деблоат Edge",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "реклама", "shopping", "bloat"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "EdgeShoppingAssistantEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "ShowRecommendationsEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-notepad-ai",
            Title = "Отключить AI-функции в Блокноте (Notepad)",
            Description = "Отключает Rewrite/AI-помощника в обновлённом Блокноте Windows 11.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Встроенные приложения AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            MinWindowsBuild = 22621,
            Tags = ["notepad", "блокнот", "ai"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-paint-ai",
            Title = "Отключить AI-функции в Paint (Cocreator / Image Creator)",
            Description = "Отключает генеративные AI-инструменты в приложении Paint.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Встроенные приложения AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            MinWindowsBuild = 22621,
            Tags = ["paint", "ai", "cocreator"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-start-recommended",
            Title = "Отключить раздел «Рекомендуем» и рекламу в меню «Пуск»",
            Description = "Убирает блок рекомендаций и рекламных советов из меню «Пуск» (включая Start_IrisRecommendations).",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Меню Пуск и Параметры",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["start", "пуск", "рекомендуем", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-start-webview2",
            Title = "Отключить веб-поиск Bing и WebView2 в меню «Пуск»",
            Description = "Снижает фоновое потребление памяти поиском и убирает веб-подгрузку в Пуске.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Меню Пуск и Параметры",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["webview2", "start", "память"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-phone-link-start",
            Title = "Убрать интеграцию «Связь с телефоном» из меню «Пуск»",
            Description = "Скрывает боковую панель Phone Link / Mobile Devices в меню «Пуск» Windows 11.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Меню Пуск и Параметры",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["phone link", "телефон", "пуск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe", "IsEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-settings-365-ads",
            Title = "Скрыть страницу «Главная» (и баннеры Microsoft 365) в Параметрах",
            Description = "Задаёт SettingsPageVisibility = \"hide:home\", скрывая всю стартовую страницу «Главная» в приложении «Параметры» вместе с карточками Microsoft 365/OneDrive.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Меню Пуск и Параметры",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            MinWindowsBuild = 22621,
            Tags = ["settings", "параметры", "365", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "SettingsPageVisibility", RegistryDataType.String, "hide:home", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-onedrive-explorer-ad",
            Title = "Убрать рекламу OneDrive и уведомления синхронизации в Проводнике",
            Description = "Отключает рекламные баннеры OneDrive и уведомления поставщиков синхронизации внутри Проводника.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "OneDrive и Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["onedrive", "explorer", "проводник", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-device-auto-app",
            Title = "Запретить автоустановку приложений от производителей устройств",
            Description = "Отключает автоматическое скачивание сопутствующих UWP-панелей (HP/Dell/Realtek и т.п.) при подключении железа.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["oem", "драйверы", "приложения"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", "PreventDeviceMetadataFromNetwork", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-widgets",
            Title = "Отключить панель Виджетов (Новости и интересы)",
            Description = "Убирает кнопку виджетов с панели задач и отключает политику News and Interests / Widgets.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["widgets", "виджеты", "новости"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-chrome-ai",
            Title = "Отключить встроенные AI-функции в Google Chrome",
            Description = "Отключает Compose (HelpMeWrite), TabOrganizer и AI History Search в Google Chrome через системные политики.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Браузеры AI",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["chrome", "ai", "браузер"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "HelpMeWriteSettings", RegistryDataType.DWord, 2, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "TabOrganizerSettings", RegistryDataType.DWord, 2, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "HistorySearchSettings", RegistryDataType.DWord, 2, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-chat-taskbar",
            Title = "Скрыть иконку «Чат / Microsoft Teams» с панели задач",
            Description = "Убирает встроенную кнопку Teams Chat с панели задач Windows 11.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["teams", "чат", "панель задач"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-edge-msn-feed",
            Title = "Отключить ленту новостей MSN и сайты на новой вкладке Edge",
            Description = "Делает новую вкладку Microsoft Edge чистой и быстрой без новостей и рекламных плиток.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Деблоат Edge",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "msn", "новости", "вкладка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "NewTabPageContentEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "NewTabPageHideDefaultTopSites", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-onedrive-sync-policy",
            Title = "Запретить работу и автозапуск OneDrive на уровне политики",
            Description = "Блокирует фоновую синхронизацию и запуск OneDrive через DisableFileSyncNGSC.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "OneDrive и Проводник",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["onedrive", "политика", "синхронизация"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-hide-new-outlook-toggle",
            Title = "Скрыть переключатель «Попробовать новый Outlook» (Office Outlook)",
            Description = "Скрывает переключатель New Outlook в классическом приложении Microsoft Office Outlook.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["outlook", "почта", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Office\16.0\Outlook\Options\General", "HideNewOutlookToggle", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-start-account-notifications",
            Title = "Скрыть уведомления и бейджи аккаунта Microsoft в меню «Пуск»",
            Description = "Убирает навязчивые точки и баннеры с предложением резервного копирования и входа в учётную запись Microsoft в меню «Пуск».",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Меню Пуск и Параметры",
            RiskLevel = TweakRiskLevel.Safe,
            MinWindowsBuild = 22000,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["пуск", "аккаунт", "уведомления", "реклама", "win11"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_AccountNotifications", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-store-open-with",
            Title = "Убрать «Поиск приложения в Microsoft Store» для неизвестных файлов",
            Description = "Отключает предложение искать программу в Microsoft Store при открытии файла с неизвестным расширением.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["store", "ассоциации", "открыть с помощью", "файлы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "NoUseStoreOpenWith", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-gaming-copilot",
            Title = "Отключить Gaming Copilot и фоновые панели Xbox Game Bar",
            Description = "Отключает интеграцию Gaming Copilot / Nexus и стартовую панель Xbox Game Bar для снижения микрофризов в играх.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "AI и Copilot",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["gaming copilot", "game bar", "ai", "игры", "25h2"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\GameBar", "ShowStartupPanel", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-windows-backup-app",
            Title = "Отключить навязчивые баннеры «Архивация Windows» (Windows Backup)",
            Description = "Отключает политику запуска встроенного мастера резервного копирования в облако и сетевого бэкапа.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["backup", "архивация", "onedrive", "24h2"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Backup\Client", "DisableBackupLauncher", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Backup\Client", "DisableBackupToNetwork", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ai-disable-edge-copilot-context",
            Title = "Запретить Copilot в Edge читать содержимое открытых страниц",
            Description = "Отключает политику CopilotPageContext в Microsoft Edge, запрещая передачу контекста веб-страниц в ИИ-ассистент.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "AI и Copilot",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "copilot", "ai", "приватность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "CopilotPageContext", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "debloat-disable-edge-startup-boost",
            Title = "Отключить фоновый режим Edge и ленту новой вкладки",
            Description = "Запрещает Microsoft Edge работать в фоне после закрытия окна и скрывает рекламные блоки на новой вкладке.",
            Category = TweakCategory.AiAndDebloat,
            Subcategory = "Очистка системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "фон", "ram", "новая вкладка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "EdgeCollectionsEnabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "EdgeWorkspacesEnabled", RegistryDataType.DWord, 0, null)
            ]
        };
    }
}
