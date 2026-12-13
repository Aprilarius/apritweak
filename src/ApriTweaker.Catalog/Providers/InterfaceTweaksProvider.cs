using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class InterfaceTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        yield return new TweakDefinition
        {
            Id = "ui-classic-context-menu",
            Title = "Классическое контекстное меню Windows 10 в Windows 11",
            Description = "Возвращает полное контекстное меню по правому клику сразу без нажатия «Показать дополнительные параметры».",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["context menu", "контекстное меню", "правый клик", "win11"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-show-file-extensions",
            Title = "Показывать расширения имён файлов",
            Description = "Отображает реальные расширения (.exe, .txt, .jpg) в Проводнике — удобно для работы и защиты от маскировки вирусов.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["extensions", "расширения", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-show-hidden-files",
            Title = "Показывать скрытые файлы и папки",
            Description = "Делает видимыми скрытые каталоги вроде AppData в Проводнике.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["hidden", "скрытые", "файлы", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", RegistryDataType.DWord, 1, 2)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-open-this-pc",
            Title = "Открывать Проводник на «Этот компьютер» вместо «Главная»",
            Description = "При запуске Проводника сразу открываются диски и устройства, минуя ленту недавних файлов.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["explorer", "this pc", "проводник", "диски"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", RegistryDataType.DWord, 1, 2)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-compact-mode",
            Title = "Компактный режим Проводника",
            Description = "Уменьшает отступы между файлами и строками в Проводнике Windows 11, помещая больше элементов на экран.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["compact", "компактный", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "UseCompactMode", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-hide-explorer-gallery",
            Title = "Скрыть «Галерею» (Gallery) из боковой панели Проводника",
            Description = "Убирает пункт «Галерея» из области навигации Проводника Windows 11.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["gallery", "галерея", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-hide-explorer-home",
            Title = "Скрыть «Главная» (Home) из боковой панели Проводника",
            Description = "Убирает пункт «Главная» из дерева навигации Проводника Windows 11.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["home", "главная", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\CLSID\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "System.IsPinnedToNameSpaceTree", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-hide-recent-quick-access",
            Title = "Скрыть недавние файлы и частые папки в Быстром доступе",
            Description = "Отключает отображение недавно открытых файлов и часто используемых папок в Проводнике.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["recent", "недавние", "быстрый доступ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowRecent", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowFrequent", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-align-left",
            Title = "Выровнять панель задач по левому краю (Win11)",
            Description = "Перемещает кнопку «Пуск» и иконки панели задач влево, как в классическом интерфейсе Windows.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["taskbar", "панель задач", "слева", "пуск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-hide-search",
            Title = "Скрыть поле поиска с панели задач",
            Description = "Убирает строку/иконку поиска с панели задач (поиск по-прежнему открывается по клавише Win).",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["search", "поиск", "панель задач"],
            Choices =
            [
                new TweakChoiceOption(0, "Скрыть полностью (0)", "Hidden (0)"),
                new TweakChoiceOption(1, "Только иконка (1)", "Icon Only (1)"),
                new TweakChoiceOption(3, "Иконка и подпись (3)", "Icon & Label (3)"),
                new TweakChoiceOption(2, "Поле поиска (2)", "Search Box (2)")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-hide-taskview",
            Title = "Скрыть кнопку «Представление задач» (Task View)",
            Description = "Убирает кнопку переключения рабочих столов с панели задач (Win+Tab продолжает работать).",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["taskview", "рабочие столы", "панель задач"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowTaskViewButton", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-end-task",
            Title = "Добавить «Завершить задачу» в контекстное меню панели задач",
            Description = "Позволяет принудительно закрывать зависшие программы прямо по правому клику на иконку в панели задач.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["end task", "завершить задачу", "панель задач"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", "TaskbarEndTask", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-seconds-clock",
            Title = "Показывать секунды в часах на панели задач",
            Description = "Добавляет отображение секунд в системном трее.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["clock", "часы", "секунды"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSecondsInSystemClock", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-last-active-click",
            Title = "Мгновенное переключение последнего активного окна при клике",
            Description = "При клике по сгруппированной иконке в панели задач сразу открывает последнее окно без миниатюр.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["taskbar", "окна", "клик"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LastActiveClick", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-enable-dark-mode",
            Title = "Включить тёмную тему Windows и приложений",
            Description = "Активирует системную тёмную тему для интерфейса Windows и поддерживаемых приложений.",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["dark mode", "тёмная тема", "тема"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-transparency",
            Title = "Отключить эффекты прозрачности (Mica/Acrylic)",
            Description = "Отключает полупрозрачность окон и панелей для максимальной чёткости и экономии ресурсов GPU.",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["transparency", "прозрачность", "эффекты"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-wallpaper-quality-100",
            Title = "Отключить сжатие обоев рабочего стола (JPEG 100%)",
            Description = "Запрещает Windows сжимать обои рабочего стола до 85% качества, сохраняя исходную чёткость.",
            Details = "Для уже установленных обоев требуется повторно выбрать изображение или перезайти в сессию.",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["wallpaper", "обои", "качество", "jpeg"],
            Choices =
            [
                new TweakChoiceOption(100, "Максимум (100%)", "Maximum (100%)"),
                new TweakChoiceOption(95, "Высокое (95%)", "High (95%)"),
                new TweakChoiceOption(85, "Стандарт Windows (85%)", "Windows Default (85%)")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "JPEGImportQuality", RegistryDataType.DWord, 100, 85)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-remove-shortcut-suffix",
            Title = "Убрать суффикс «- Ярлык» при создании ярлыков",
            Description = "Новые ярлыки создаются с чистым именем без добавления «- Ярлык» в конце.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["shortcut", "ярлык", "суффикс"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "link", RegistryDataType.Binary, new byte[] { 0, 0, 0, 0 }, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-sticky-keys",
            Title = "Отключить всплывающее окно «Залипание клавиш» (5x Shift)",
            Description = "Отключает раздражающий диалог Sticky Keys и горячую клавишу 5-кратного нажатия Shift.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["sticky keys", "залипание", "shift", "клавиатура"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", RegistryDataType.String, "506", "510")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-aero-shake",
            Title = "Отключить сворачивание окон встряхиванием (Aero Shake)",
            Description = "Предотвращает случайное сворачивание всех окон при резком перетаскивании заголовка.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["aero shake", "окна", "встряхивание"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "DisallowShaking", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-enable-verbose-status",
            Title = "Подробные статусы загрузки и выхода (Verbose Messages)",
            Description = "Показывает детальные сообщения о выполняемых процессах при входе, перезагрузке и обновлении Windows.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["verbose", "загрузка", "статус"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-bing-copilot-hotkey-alt-tab-tabs",
            Title = "Не показывать вкладки Edge в Alt+Tab",
            Description = "В Alt+Tab отображаются только реальные окна приложений, без дублирования открытых вкладок браузера Edge.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["alt+tab", "edge", "вкладки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "MultiTaskingAltTabFilter", RegistryDataType.DWord, 3, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-enthusiast-dialog",
            Title = "Подробный график копирования и перемещения файлов",
            Description = "Окно копирования в Проводнике всегда открывается развёрнутым с графиком скорости.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["копирование", "график", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager", "EnthusiastMode", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-show-merge-conflicts",
            Title = "Показывать предупреждение о слиянии папок",
            Description = "Отключает скрытие диалога подтверждения при объединении папок с одинаковыми именами.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["слияние", "папки", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideMergeConflicts", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-hide-3d-objects",
            Title = "Скрыть папку «3D-объекты» из «Этот компьютер» (Win 10)",
            Description = "Убирает редко используемую системную папку «3D-объекты» из навигации (только Windows 10; в Windows 11 папка удалена).",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            MaxWindowsBuild = 19045,
            Tags = ["3d", "проводник", "папки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{31C0DD25-9439-4F12-BF41-7FF4EDA38722}\PropertyBag", "ThisPCPolicy", RegistryDataType.String, "Hide", "Show")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-hide-duplicate-drives",
            Title = "Убрать дубликаты съёмных дисков в боковой панели Проводника",
            Description = "Съёмные флешки отображаются только внутри «Этот компьютер», не дублируясь в корне дерева.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["флешки", "usb", "диски", "проводник"],
            Operations =
            [
                new CommandOperation(
                    "Remove-Item -LiteralPath 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Desktop\\NameSpace\\DelegateFolders\\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}' -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item -LiteralPath 'HKLM:\\SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Desktop\\NameSpace\\DelegateFolders\\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}' -Recurse -Force -ErrorAction SilentlyContinue",
                    "New-Item -Path 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Desktop\\NameSpace\\DelegateFolders\\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}' -Value 'Removable Drives' -Force | Out-Null; New-Item -Path 'HKLM:\\SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Desktop\\NameSpace\\DelegateFolders\\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}' -Value 'Removable Drives' -Force | Out-Null",
                    "-not (Test-Path -LiteralPath 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Desktop\\NameSpace\\DelegateFolders\\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-give-access",
            Title = "Убрать «Предоставить доступ» из контекстного меню",
            Description = "Очищает правый клик на файлах и папках от редко используемого пункта общего доступа.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["контекстное меню", "доступ", "share"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{f81e9010-6ea4-11ce-a7ff-00aa003ca9f6}", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-include-library",
            Title = "Убрать «Включить в библиотеку» из контекстного меню",
            Description = "Убирает устаревший пункт добавления папок в библиотеки Windows.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["библиотека", "контекстное меню"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{3dad6c5d-2167-4cae-9914-f99e41c12cfa}", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-share",
            Title = "Убрать современный пункт «Поделиться» из контекстного меню",
            Description = "Блокирует Shell Extension ModernSharing в контекстном меню Проводника.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["поделиться", "share", "контекстное меню"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{e2bf9676-5f8f-435c-97eb-11607a5bedf7}", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-taskbar-never-combine",
            Title = "Никогда не группировать кнопки на панели задач",
            Description = "Каждое окно отображается на панели задач отдельно с заголовком, как в классическом Windows.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["группировка", "панель задач", "окна"],
            Choices =
            [
                new TweakChoiceOption(2, "Никогда не группировать (2)", "Never Combine (2)"),
                new TweakChoiceOption(1, "При нехватке места (1)", "When Taskbar Is Full (1)"),
                new TweakChoiceOption(0, "Всегда группировать (0)", "Always Combine (0)")
            ],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarGlomLevel", RegistryDataType.DWord, 2, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-snap-assist",
            Title = "Отключить подсказки Snap Assist при привязке окон",
            Description = "Отключает автоматическое предложение выбрать второе окно при перетаскивании окна к краю экрана.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["snap", "окна", "привязка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "SnapAssist", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-desktop-spotlight",
            Title = "Скрыть иконку «Узнать больше об этом изображении» (Spotlight)",
            Description = "Убирает системный ярлык Windows Spotlight с рабочего стола.",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["spotlight", "рабочий стол", "ярлык"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel", "{2cc5ca98-6485-489a-920e-b3e88a6ccce3}", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-start-more-pins",
            Title = "Больше закреплённых значков в меню «Пуск» (Win11)",
            Description = "Расширяет область закреплённых приложений в меню «Пуск» за счёт уменьшения блока рекомендаций.",
            Category = TweakCategory.Interface,
            Subcategory = "Меню Пуск",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22621,
            Tags = ["пуск", "pins", "закрепленные"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_Layout", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-desktop-show-this-pc",
            Title = "Показывать значок «Этот компьютер» на рабочем столе",
            Description = "Добавляет системный значок «Этот компьютер» на рабочий стол.",
            Category = TweakCategory.Interface,
            Subcategory = "Рабочий стол",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["рабочий стол", "этот компьютер", "иконки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel", "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-classic-alt-tab",
            Title = "Классический лёгкий переключатель окон Alt+Tab",
            Description = "Показывает быстрые компактные иконки вместо больших превью при нажатии Alt+Tab.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["alt+tab", "классический", "окна"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "AltTabSettings", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-audio-ducking",
            Title = "Не снижать громкость других программ во время звонков",
            Description = "Отключает автоматическое приглушение музыки и игр при входящих звонках или подключении микрофона.",
            Category = TweakCategory.Interface,
            Subcategory = "Звук и уведомления",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["звук", "громкость", "звонки", "микрофон"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Multimedia\Audio", "UserDuckingPreference", RegistryDataType.DWord, 3, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-checkboxes",
            Title = "Показывать флажки (чекбоксы) для выбора файлов в Проводнике",
            Description = "Позволяет отмечать несколько файлов и папок одним кликом без удержания Ctrl.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["чекбоксы", "флажки", "выделение", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "AutoCheckSelect", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-window-snapping",
            Title = "Отключить прилипание окон к краям экрана (Aero Snap)",
            Description = "Полезно при работе на ультрашироких мониторах, если прилипание окон к краю мешает.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["snap", "окна", "прилипание"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "WindowArrangementActive", RegistryDataType.String, "0", "1")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-hide-onedrive-nav-pane",
            Title = "Скрыть папку OneDrive из боковой панели Проводника",
            Description = "Убирает значок OneDrive из дерева навигации слева, не удаляя само приложение.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["onedrive", "проводник", "навигация"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}", "System.IsPinnedToNameSpaceTree", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-snap-layouts-flyout",
            Title = "Отключить всплывающие макеты Snap при наведении на кнопку «Развернуть»",
            Description = "Убирает выпадающую сетку выбора макета экрана при случайном наведении мыши на кнопку максимизации окна.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            MinWindowsBuild = 22000,
            Tags = ["snap", "макеты", "окна"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "EnableSnapAssistFlyout", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-lockscreen-disable-blur",
            Title = "Отключить размытие фона экрана входа (Acrylic Blur)",
            Description = "Обои экрана входа в систему отображаются чёткими без эффекта матового размытия.",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["экран входа", "размытие", "blur"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "DisableAcrylicBackgroundOnLogon", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-status-bar",
            Title = "Всегда показывать строку состояния в Проводнике",
            Description = "Отображает количество файлов и размер выделения внизу окна Проводника.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["строка состояния", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowStatusBar", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-desktop-show-user-folder",
            Title = "Показывать папку пользователя на рабочем столе",
            Description = "Добавляет быстрый доступ к домашней папке пользователя на рабочий стол.",
            Category = TweakCategory.Interface,
            Subcategory = "Рабочий стол",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["рабочий стол", "папка пользователя"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel", "{59031a47-3f72-44a7-89c5-5595fe6b30ee}", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-lockscreen",
            Title = "Отключить экран блокировки (сразу ввод пароля/PIN)",
            Description = "Пропускает шторку экрана блокировки при пробуждении и загрузке ПК.",
            Details = "Политика NoLockScreen поддерживается только в редакциях Pro, Enterprise и Education (в Home игнорируется).",
            Category = TweakCategory.Interface,
            Subcategory = "Темы и эффекты",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["экран блокировки", "lockscreen", "пароль"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreen", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-enable-numlock-startup",
            Title = "Включать NumLock автоматически при запуске Windows",
            Description = "Активирует цифровой блок клавиатуры ещё на экране входа в систему.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresSignOut,
            Tags = ["numlock", "клавиатура", "загрузка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.UsersDefault, @"Control Panel\Keyboard", "InitialKeyboardIndicators", RegistryDataType.String, "2", "2147483648"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Keyboard", "InitialKeyboardIndicators", RegistryDataType.String, "2", "0")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-recently-added-start",
            Title = "Скрыть «Недавно добавленные» приложения в меню «Пуск»",
            Description = "Убирает верхний блок только что установленных программ из меню «Пуск».",
            Category = TweakCategory.Interface,
            Subcategory = "Меню Пуск",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["пуск", "недавние", "приложения"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecentlyAddedApps", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-taskbar-badges",
            Title = "Скрыть числовые значки (бейджи) на кнопках панели задач",
            Description = "Убирает красные кружки со счётчиками уведомлений с иконок на панели задач.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["бейджи", "панель задач", "уведомления"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarBadges", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-fast-mouse-hover",
            Title = "Ускорить время срабатывания наведения мыши (MouseHoverTime = 10)",
            Description = "Уменьшает задержку всплывающих подсказок и подменю при наведении курсора с 400 до 10 мс.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["мышь", "подсказки", "отклик"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Mouse", "MouseHoverTime", RegistryDataType.String, "10", "400")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-cast-to-device",
            Title = "Убрать «Передать на устройство» из контекстного меню",
            Description = "Очищает правый клик на аудио, видео и изображениях от пункта Cast to Device.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["контекстное меню", "cast", "медиа"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{7AD84985-87B4-4a16-BE58-8B72A5B390F7}", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-edit-paint",
            Title = "Убрать «Изменить в Paint» из контекстного меню изображений",
            Description = "Удаляет пункт быстрого открытия в классическом Paint из контекстного меню картинок.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["paint", "контекстное меню", "картинки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\SystemFileAssociations\image\shell\edit", "ProgrammaticAccessOnly", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-edit-clipchamp",
            Title = "Убрать «Изменить с помощью Clipchamp» из контекстного меню видео",
            Description = "Убирает навязчивый пункт видеоредактора Clipchamp при правом клике на видеофайлах.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["clipchamp", "видео", "контекстное меню"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{8AB635F8-9A67-4698-AB99-784AD929F3B4}", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-remove-print",
            Title = "Убрать пункт «Печать» из контекстного меню изображений",
            Description = "Очищает контекстное меню картинок от пункта Print, если у вас нет принтера.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["печать", "print", "контекстное меню"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\SystemFileAssociations\image\shell\print", "ProgrammaticAccessOnly", RegistryDataType.String, "", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-hide-music-folder",
            Title = "Скрыть папку «Музыка» из «Этот компьютер»",
            Description = "Убирает библиотечную папку «Музыка» из раздела «Этот компьютер» в Проводнике.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["музыка", "проводник", "папки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{a0c69a99-21c8-4671-8703-7934162fcf1d}\PropertyBag", "ThisPCPolicy", RegistryDataType.String, "Hide", "Show")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-hide-pictures-folder",
            Title = "Скрыть папку «Изображения» из «Этот компьютер»",
            Description = "Убирает библиотечную папку «Изображения» из раздела «Этот компьютер».",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["изображения", "проводник", "папки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{0ddd015d-b06c-45d5-8c4c-f59713854639}\PropertyBag", "ThisPCPolicy", RegistryDataType.String, "Hide", "Show")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-hide-videos-folder",
            Title = "Скрыть папку «Видео» из «Этот компьютер»",
            Description = "Убирает библиотечную папку «Видео» из раздела «Этот компьютер».",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["видео", "проводник", "папки"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{35286a68-3c57-41a1-bbb1-0eae73d76c95}\PropertyBag", "ThisPCPolicy", RegistryDataType.String, "Hide", "Show")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-show-full-path-title",
            Title = "Показывать полный путь в заголовке окна Проводника",
            Description = "Отображает полный путь к текущей папке в заголовке окна Проводника (FullPath = 1).",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["путь", "проводник", "заголовок"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\CabinetState", "FullPath", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-disable-folder-discovery",
            Title = "Отключить автоопределение типа папок в Проводнике",
            Description = "Ускоряет открытие больших папок и запрещает Проводнику самовольно менять вид столбцов на «Изображения» или «Музыка».",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["проводник", "папки", "скорость", "foldertype"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell", "FolderType", RegistryDataType.String, "NotSpecified", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-always-show-scrollbars",
            Title = "Всегда показывать полосы прокрутки (отключить автоскрытие)",
            Description = "Запрещает Windows автоматически сужать и скрывать скроллбары в «Параметрах» и современных приложениях.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["скроллбар", "прокрутка", "удобство"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Accessibility", "DynamicScrollbars", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-expand-current-folder",
            Title = "Автоматически раскрывать текущую папку в боковой панели Проводника",
            Description = "Дерево каталогов слева всегда автоматически синхронизируется и раскрывается до открытой папки.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["проводник", "дерево", "папки", "навигация"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "NavPaneExpandToCurrentFolder", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-drive-letters-first",
            Title = "Показывать буквы дисков перед их названиями в Проводнике",
            Description = "Отображает диски в формате «(C:) Локальный диск» вместо «Локальный диск (C:)» для быстрой навигации.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["диски", "буквы", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowDriveLettersFirst", RegistryDataType.DWord, 4, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-separate-process",
            Title = "Запускать окна Проводника в отдельном процессе (SeparateProcess)",
            Description = "Изолирует окна Проводника от оболочки рабочего стола: зависание папки не перезапустит панель задач.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["проводник", "стабильность", "процесс"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "SeparateProcess", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-show-super-hidden",
            Title = "Показывать защищённые системные файлы ОС в Проводнике",
            Description = "Делает видимыми защищённые системные файлы (desktop.ini, bootmgr и др.) — полезно для администрирования и отладки.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["системные файлы", "скрытые", "админ", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSuperHidden", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-disable-network-thumbsdb",
            Title = "Не создавать скрытые файлы Thumbs.db в сетевых папках",
            Description = "Запрещает Проводнику кэшировать миниатюры в Thumbs.db на сетевых дисках и NAS, устраняя ошибки блокировки папок.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["thumbs.db", "сеть", "nas", "smb", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableThumbsDBOnNetworkFolders", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-new-app-alert",
            Title = "Убрать уведомление «Есть новые приложения для этого типа файла»",
            Description = "Отключает всплывающие подсказки Windows при установке новых программ, умеющих открывать те же расширения файлов.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["уведомления", "ассоциации", "приложения"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "NoNewAppAlert", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-desktop-show-control-panel",
            Title = "Показывать значок «Панель управления» на рабочем столе",
            Description = "Добавляет классический значок «Панель управления» на рабочий стол для быстрого доступа к системным настройкам.",
            Category = TweakCategory.Interface,
            Subcategory = "Рабочий стол",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["рабочий стол", "панель управления", "значок", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel", "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-enable-classic-photo-viewer",
            Title = "Включить классический «Просмотр фотографий Windows»",
            Description = "Регистрирует быстрый классический Windows Photo Viewer в списке приложений «Открыть с помощью» для JPG, PNG, BMP, GIF и JFIF.",
            Category = TweakCategory.Interface,
            Subcategory = "Удобство работы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["фото", "photo viewer", "изображения", "классика"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".jpg", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".jpeg", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".png", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".bmp", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".gif", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".jfif", RegistryDataType.String, "PhotoViewer.FileAssoc.Tiff", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-context-add-take-ownership",
            Title = "Добавить «Стать владельцем (Admin)» в контекстное меню файлов",
            Description = "Добавляет удобный пункт ПКМ для быстрого получения прав владельца на защищённые файлы через takeown и icacls.",
            Details = "Продвинутый админ-инструмент: не применяйте на системные каталоги C:\\Windows или C:\\Program Files\\WindowsApps.",
            Category = TweakCategory.Interface,
            Subcategory = "Контекстное меню",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            ExcludeFromStore = true,
            Tags = ["take ownership", "владелец", "пкм", "контекстное меню", "админ"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell\ApriTakeOwnership", "MUIVerb", RegistryDataType.String, "Стать владельцем (Admin)", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell\ApriTakeOwnership", "HasLUAShield", RegistryDataType.String, "", null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell\ApriTakeOwnership\command", "", RegistryDataType.String, "cmd.exe /c takeown /f \"%1\" && icacls \"%1\" /grant *S-1-5-32-544:F", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-show-enc-colors",
            Title = "Подсвечивать сжатые и зашифрованные файлы NTFS цветом",
            Description = "Отображает сжатые файлы NTFS синим цветом, а зашифрованные EFS — зелёным прямо в Проводнике.",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["ntfs", "проводник", "цвета", "сжатие"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCompColor", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-low-disk-warning",
            Title = "Отключить уведомления «Недостаточно места на диске»",
            Description = "Убирает повторяющиеся системные предупреждения о заполнении диска в Проводнике.",
            Category = TweakCategory.Interface,
            Subcategory = "Уведомления и рабочий стол",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["диск", "уведомления", "место", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoLowDiskSpaceChecks", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-enable-classic-volume-mixer",
            Title = "Включить классический регулятор громкости в трее",
            Description = "Возвращает вертикальный классический ползунок громкости Windows (EnableMtcUvc = 0).",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["звук", "громкость", "микшер", "классика"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\MTCUVC", "EnableMtcUvc", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-disable-aero-peek",
            Title = "Отключить предпросмотр рабочего стола Aero Peek",
            Description = "Отключает прозрачный предпросмотр рабочего стола при наведении на правый угол панели задач.",
            Category = TweakCategory.Interface,
            Subcategory = "Панель задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["aero peek", "dwm", "панель задач", "анимации"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "ui-explorer-disable-recent-docs-history",
            Title = "Не сохранять историю недавно открытых документов",
            Description = "Запрещает Windows вести журнал недавно открытых файлов и документов (NoRecentDocsHistory = 1).",
            Category = TweakCategory.Interface,
            Subcategory = "Проводник",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["история", "документы", "приватность", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRecentDocsHistory", RegistryDataType.DWord, 1, null)
            ]
        };
    }
}
