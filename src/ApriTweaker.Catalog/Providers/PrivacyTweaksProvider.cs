using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class PrivacyTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        yield return new TweakDefinition
        {
            Id = "privacy-disable-telemetry",
            Title = "Отключить телеметрию Windows",
            Description = "Снижает уровень диагностических данных Windows до минимально возможного (Security/0) и блокирует сбор статистики.",
            Details = "Устанавливает AllowTelemetry = 0 в DataCollection (в Home/Pro Windows ограничивает уровень значением 1 Required; значение 0 действует в Enterprise/Education). Для полной блокировки также отключите службу DiagTrack.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["telemetry", "диагностика", "слежка", "privacy"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-advertising-id",
            Title = "Отключить рекламный идентификатор (Advertising ID)",
            Description = "Запрещает приложениям использовать уникальный рекламный ID для персонализированной рекламы.",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["ads", "реклама", "tracking", "id"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-tailored-experiences",
            Title = "Отключить персонализированные возможности",
            Description = "Запрещает Microsoft использовать диагностические данные для показа персональных советов и рекламы.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["tailored", "реклама", "советы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-activity-history",
            Title = "Отключить журнал действий (Activity History)",
            Description = "Отключает сбор и отправку истории запусков приложений, открытых файлов и веб-активности в Microsoft.",
            Category = TweakCategory.Privacy,
            Subcategory = "История и синхронизация",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["activity", "timeline", "история"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-bing-search",
            Title = "Отключить поиск Bing в меню «Пуск» (Legacy)",
            Description = "Устанавливает BingSearchEnabled = 0 (действует на старых сборках Windows 10; для Windows 10 2004+ и Windows 11 используйте DisableSearchBoxSuggestions).",
            Category = TweakCategory.Privacy,
            Subcategory = "Поиск и Bing",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["bing", "search", "поиск", "cortana"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-search-highlights",
            Title = "Отключить «Интересное в поиске» (Search Highlights)",
            Description = "Убирает динамические иллюстрации, новости и подборки Bing из панели поиска.",
            Category = TweakCategory.Privacy,
            Subcategory = "Поиск и Bing",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["search", "highlights", "поиск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-feedback",
            Title = "Отключить запросы отзывов Windows",
            Description = "Отключает всплывающие окна Windows Feedback с просьбами оценить систему.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["feedback", "отзывы", "siuf"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-windows-suggestions",
            Title = "Отключить советы и рекомендации Windows (ContentDelivery)",
            Description = "Блокирует рекламные подсказки на экране блокировки, в Параметрах, Проводнике и меню «Пуск».",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["suggestions", "реклама", "подсказки", "contentdelivery"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-silent-apps",
            Title = "Запретить тихую автоустановку рекламных приложений",
            Description = "Запрещает Windows автоматически скачивать и устанавливать спонсорские UWP-приложения (Candy Crush, TikTok и т.п.).",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["silent", "bloat", "apps", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "PreInstalledAppsEnabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "OemPreInstalledAppsEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-lockscreen-tips",
            Title = "Отключить факты и подсказки на экране блокировки",
            Description = "Убирает текстовые ссылки и рекламные подсказки с экрана блокировки Windows.",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["lockscreen", "экран блокировки", "советы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-welcome-experience",
            Title = "Отключить экран приветствия после обновлений",
            Description = "Отключает показ «Windows Welcome Experience» и предложений настроить облачные сервисы после апдейтов.",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["welcome", "обновление", "oobe"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-310093Enabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-location",
            Title = "Отключить службы геолокации Windows",
            Description = "Запрещает системе и приложениям определять физическое местоположение устройства.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["location", "геолокация", "gps"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-language-list",
            Title = "Запретить сайтам доступ к списку языков",
            Description = "Отключает передачу списка установленных языков Windows веб-сайтам для фингерпринтинга.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["language", "язык", "браузер", "privacy"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-app-launch-tracking",
            Title = "Отключить отслеживание запуска приложений в Пуске",
            Description = "Отключает сбор статистики частоты запуска программ для персонализации меню «Пуск».",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["start", "tracking", "запуск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-inking-typing",
            Title = "Отключить персонализацию ввода текста и рукописного ввода",
            Description = "Запрещает системе собирать локальный словарь вводимых слов и шаблоны печати.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["typing", "inking", "ввод", "словарь"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", RegistryDataType.DWord, 1, 0),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", RegistryDataType.DWord, 1, 0),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Personalization\Settings", "AcceptedPrivacyPolicy", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-error-reporting",
            Title = "Отключить отчёты об ошибках Windows (WER)",
            Description = "Запрещает автоматическую отправку дампов памяти и отчётов о сбоях в Microsoft.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wer", "error", "ошибки", "дампы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-save-zone-info",
            Title = "Не сохранять метку зоны для скачанных файлов (Zone.Identifier)",
            Description = "Отключает запись метки зоны (Mark of the Web) для загруженных файлов, убирая предупреждения при их запуске.",
            Details = "ВНИМАНИЕ: отключение Zone.Identifier ослабляет защитные механизмы SmartScreen, защищённого просмотра Office и политики PowerShell RemoteSigned.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            ExcludeFromStore = true,
            Tags = ["zone", "smartscreen", "блокировка файлов"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", "SaveZoneInformation", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-find-my-device",
            Title = "Отключить службу «Поиск устройства» (Find My Device)",
            Description = "Отключает периодическую отправку координат ПК на серверы Microsoft.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["find my device", "геолокация", "поиск устройства"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-clipboard-cloud",
            Title = "Отключить облачную синхронизацию буфера обмена",
            Description = "Запрещает отправку скопированного текста и изображений между устройствами через облако Microsoft.",
            Category = TweakCategory.Privacy,
            Subcategory = "История и синхронизация",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["clipboard", "буфер обмена", "облако"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-edge-telemetry",
            Title = "Отключить диагностику и персонализацию рекламы в Edge",
            Description = "Блокирует отправку телеметрии использования браузера Microsoft Edge и рекламную персонализацию.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["edge", "телеметрия", "реклама"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "DiagnosticData", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-consumer-features",
            Title = "Отключить Windows Consumer Features (блокировка облачной рекламы)",
            Description = "Запрещает Windows загружать рекламные плитки, предложения Store и облачный контент через политику CloudContent.",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["cloudcontent", "consumer", "реклама", "store"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableSoftLanding", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-lockscreen-camera",
            Title = "Запретить включение камеры на экране блокировки",
            Description = "Блокирует случайный или несанкционированный запуск камеры до входа в систему.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["камера", "экран блокировки", "приватность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreenCamera", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-nvidia-telemetry",
            Title = "Отключить службу телеметрии NVIDIA (NvTelemetryContainer)",
            Description = "Останавливает и отключает фоновый сбор статистики драйвера NVIDIA (если установлен).",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["nvidia", "телеметрия", "служба"],
            Operations =
            [
                new ServiceOperation("NvTelemetryContainer", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-cloud-search",
            Title = "Отключить облачный поиск по аккаунту Microsoft в Поиске Windows",
            Description = "Запрещает системе подмешивать облачные файлы OneDrive и почты в локальный поиск.",
            Category = TweakCategory.Privacy,
            Subcategory = "Поиск и Bing",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["облако", "поиск", "onedrive"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCloudSearch", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-online-speech",
            Title = "Отключить облачное распознавание речи",
            Description = "Запрещает отправку голосовых запросов на серверы Microsoft для онлайн-распознавания.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["речь", "микрофон", "голос", "облако"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-explorer-search-history",
            Title = "Отключить веб-подсказки Bing и историю в поиске Проводника и Пуска",
            Description = "Задаёт политику DisableSearchBoxSuggestions = 1, отключая онлайн-подсказки Bing и сохранение истории поиска в Проводнике и меню «Пуск».",
            Category = TweakCategory.Privacy,
            Subcategory = "Поиск и Bing",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["поиск", "история", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-inventory-collector",
            Title = "Отключить сбор инвентаря установленных программ (Inventory)",
            Description = "Запрещает службе телеметрии сканировать список установленных приложений и драйверов.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["инвентарь", "телеметрия", "приложения"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-steps-recorder",
            Title = "Отключить средство записи действий пользователя (Steps Recorder)",
            Description = "Отключает встроенный инструмент записи шагов и скриншотов psr.exe политикой DisableUAR.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["psr", "запись действий", "приватность"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableUAR", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-handwriting-reports",
            Title = "Отключить отправку отчётов об ошибках рукописного ввода",
            Description = "Блокирует отправку образцов рукописного текста в Microsoft.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["рукописный ввод", "отчеты", "телеметрия"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\HandwritingErrorReports", "PreventHandwritingErrorReports", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-wmp-codec-telemetry",
            Title = "Запретить Windows Media Player автозагрузку кодеков и метаданных",
            Description = "Предотвращает обращение системных медиаплееров к онлайн-сервисам метаданных.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["медиа", "wmp", "кодеки", "метаданные"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"SOFTWARE\Policies\Microsoft\WindowsMediaPlayer", "PreventCodecDownload", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-cortana-policy",
            Title = "Отключить Cortana на уровне системной политики (Legacy)",
            Description = "Блокирует устаревшую службу Cortana политикой AllowCortana = 0 (актуально для Windows 10; в Windows 11 23H2+ удалена).",
            Category = TweakCategory.Privacy,
            Subcategory = "Поиск и Bing",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["cortana", "поиск", "политика"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-ab-experiments",
            Title = "Отключить A/B эксперименты функций Microsoft (MDM Policy)",
            Description = "Задаёт политику AllowExperimentation = 0 в PolicyManager (на неуправляемых ПК без MDM может игнорироваться).",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["эксперименты", "телеметрия", "тесты"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\PolicyManager\current\device\System", "AllowExperimentation", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-settings-sync",
            Title = "Отключить синхронизацию тем и настроек с аккаунтом Microsoft",
            Description = "Держит ваши локальные настройки интерфейса строго на этом устройстве.",
            Category = TweakCategory.Privacy,
            Subcategory = "История и синхронизация",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["синхронизация", "облако", "настройки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\SettingSync", "DisableSettingSync", RegistryDataType.DWord, 2, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\SettingSync", "DisableSettingSyncUserOverride", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-scoobe-setup",
            Title = "Отключить экран «Завершите настройку устройства» (SCOOBE)",
            Description = "Блокирует полноэкранные предложения настроить OneDrive, Microsoft 365 и Windows Hello после обновлений.",
            Category = TweakCategory.Privacy,
            Subcategory = "Реклама и отслеживание",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["scoobe", "oobe", "реклама", "обновление"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-firefox-telemetry",
            Title = "Отключить телеметрию, исследования и Pocket в Mozilla Firefox",
            Description = "Применяет официальные политики Firefox (DisableTelemetry, DisableFirefoxStudies, DisablePocket).",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["firefox", "браузер", "телеметрия", "pocket"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableFirefoxStudies", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisablePocket", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-office-telemetry",
            Title = "Отключить телеметрию и отправку отзывов в Microsoft Office",
            Description = "Отключает сбор клиентской телеметрии, опросов и скриншотов в приложениях Microsoft Office (2016/2019/2021/365).",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["office", "word", "excel", "телеметрия"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\Common\ClientTelemetry", "DisableTelemetry", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\Common\Feedback", "Enabled", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\Common\Feedback", "IncludeScreenshot", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-nearby-sharing",
            Title = "Отключить функцию «Поделиться рядом» (Nearby Sharing)",
            Description = "Выключает фоновый обмен файлами и ссылками с ближайшими устройствами по Bluetooth и Wi-Fi.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["nearby", "обмен", "bluetooth", "wifi"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\CDP", "CdpSessionUserAuthzPolicy", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\CDP", "NearShareChannelUserAuthzPolicy", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-dev-cli-telemetry",
            Title = "Отключить телеметрию .NET CLI и PowerShell 7",
            Description = "Задаёт системные переменные среды DOTNET_CLI_TELEMETRY_OPTOUT=1 и POWERSHELL_TELEMETRY_OPTOUT=1 для разработчиков и админов.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresSignOut,
            Tags = ["dotnet", "powershell", "разработка", "телеметрия", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "DOTNET_CLI_TELEMETRY_OPTOUT", RegistryDataType.String, "1", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "POWERSHELL_TELEMETRY_OPTOUT", RegistryDataType.String, "1", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-camera",
            Title = "Запретить приложениям доступ к веб-камере (ConsentStore)",
            Description = "Глобально блокирует доступ UWP/Store-приложений к камере через политику CapabilityAccessManager.",
            Details = "Внимание: после включения приложения видеосвязи из Microsoft Store не смогут использовать камеру до отката твика.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["камера", "camera", "webcam", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-microphone",
            Title = "Запретить приложениям доступ к микрофону (ConsentStore)",
            Description = "Глобально блокирует доступ UWP/Store-приложений к микрофону через политику CapabilityAccessManager.",
            Details = "Внимание: приложения голосовой связи из Microsoft Store потеряют доступ к микрофону до отката твика.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["микрофон", "microphone", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-contacts",
            Title = "Запретить приложениям доступ к контактам",
            Description = "Запрещает приложениям Windows читать адресную книгу и контакты пользователя.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["контакты", "contacts", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\contacts", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-call-history",
            Title = "Запретить приложениям доступ к истории звонков",
            Description = "Запрещает приложениям Windows читать журнал звонков (Phone Link / UWP).",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["звонки", "call history", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\phoneCallHistory", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-notifications",
            Title = "Запретить приложениям читать чужие уведомления",
            Description = "Отключает доступ UWP-приложений к системному прослушивателю уведомлений (userNotificationListener).",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["уведомления", "notifications", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userNotificationListener", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-app-diagnostics",
            Title = "Запретить приложениям собирать диагностику других программ",
            Description = "Блокирует доступ UWP-приложений к диагностической информации о других запущенных приложениях.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["диагностика", "appDiagnostics", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appDiagnostics", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-account-info",
            Title = "Запретить приложениям доступ к имени и фото учётной записи",
            Description = "Запрещает приложениям Windows получать имя, аватар и данные профиля пользователя (userAccountInformation).",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["аккаунт", "профиль", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userAccountInformation", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-consent-deny-radios",
            Title = "Запретить приложениям управлять Bluetooth и радиомодулями",
            Description = "Не позволяет UWP-приложениям самостоятельно включать или отключать Bluetooth и беспроводные адаптеры.",
            Category = TweakCategory.Privacy,
            Subcategory = "Доступ к данным",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["bluetooth", "radios", "приватность", "consentstore"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\radios", "Value", RegistryDataType.String, "Deny", "Allow")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-vs-telemetry",
            Title = "Отключить телеметрию Visual Studio (SQM / Telemetry)",
            Description = "Выключает сбор диагностических данных Visual Studio и программу улучшения качества SQM.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["visual studio", "sqm", "разработка", "телеметрия"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", RegistryDataType.DWord, 1, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\VisualStudio\SQM", "OptIn", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "privacy-disable-adobe-telemetry",
            Title = "Отключить телеметрию Adobe Acrobat / Reader DC",
            Description = "Отключает отправку статистики использования Adobe Acrobat/Reader DC через политику bUsageMeasurement = 0.",
            Category = TweakCategory.Privacy,
            Subcategory = "Телеметрия и диагностика",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["adobe", "acrobat", "pdf", "телеметрия"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Adobe\Adobe Acrobat\DC\FeatureLockDown", "bUsageMeasurement", RegistryDataType.DWord, 0, null)
            ]
        };
    }
}
