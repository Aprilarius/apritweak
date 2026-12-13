using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class PerformanceAndGamingTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        yield return new TweakDefinition
        {
            Id = "perf-enable-game-mode",
            Title = "Включить игровой режим (Game Mode)",
            Description = "Приоритезирует ресурсы CPU/GPU под активную игру и подавляет фоновые уведомления/обновления во время игры.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Safe,
            Tags = ["game mode", "игры", "fps"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-enable-hags",
            Title = "Включить аппаратное планирование GPU (HAGS)",
            Description = "Передаёт управление видеопамятью с CPU на GPU (HwSchMode = 2). Помогает в играх и с DLSS Frame Generation.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["hags", "gpu", "видеокарта", "fps"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", RegistryDataType.DWord, 2, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-game-dvr",
            Title = "Отключить фоновую запись Game DVR и Game Bar",
            Description = "Отключает фоновый захват видео GameDVR, снижая задержки ввода и просадки FPS.",
            Details = "На процессорах AMD Ryzen X3D с двумя CCD Game Bar используется для определения игр; также при нажатии Win+G возможно окно ms-gamebar.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresSignOut,
            Tags = ["gamedvr", "game bar", "fps", "latency"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", RegistryDataType.DWord, 0, 1),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-mouse-acceleration",
            Title = "Отключить повышенную точность указателя (ускорение мыши)",
            Description = "Обеспечивает честный линейный отклик мыши 1:1 — стандарт для шутеров и точной работы.",
            Category = TweakCategory.Performance,
            Subcategory = "Ввод и отклик",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["mouse", "мышь", "акселерация", "aim"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", RegistryDataType.String, "0", "1"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", RegistryDataType.String, "0", "6"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", RegistryDataType.String, "0", "10")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-startup-delay",
            Title = "Отключить искусственную задержку автозапуска программ",
            Description = "Убирает 10-секундную паузу Windows перед запуском пользовательских программ при входе в систему.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["startup", "автозапуск", "ускорение"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-fast-shutdown",
            Title = "Ускорить закрытие зависших программ при выключении",
            Description = "Уменьшает таймаут ожидания завершения служб и приложений перед выключением ПК.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["shutdown", "выключение", "ускорение"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "WaitToKillAppTimeout", RegistryDataType.String, "2000", "20000"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop", "HungAppTimeout", RegistryDataType.String, "2000", "5000"),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", RegistryDataType.String, "2000", "5000")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-fast-startup",
            Title = "Отключить «Быстрый запуск» (Fast Startup)",
            Description = "Обеспечивает чистое выключение ядра и драйверов (полезно при проблемах со сном, dual-boot и стабильностью).",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["fast startup", "быстрый запуск", "питание"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-hibernation",
            Title = "Отключить гибернацию и удалить hiberfil.sys",
            Description = "Освобождает несколько гигабайт на системном SSD (не рекомендуется для ноутбуков, если нужна гибернация).",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["hibernation", "гибернация", "диск", "ssd"],
            Operations =
            [
                new CommandOperation(
                    "powercfg /hibernate off",
                    "powercfg /hibernate on",
                    "$p = (Get-ItemProperty -LiteralPath 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Power' -Name 'HibernateEnabled' -ErrorAction SilentlyContinue); ($null -ne $p -and $p.HibernateEnabled -eq 0)",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-ultimate-power-plan",
            Title = "Активировать схему питания «Максимальная производительность»",
            Description = "Включает скрытый профиль Ultimate Performance (рекомендуется для настольных ПК, не для ноутбуков от батареи).",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["power plan", "производительность", "питание"],
            Operations =
            [
                new CommandOperation(
                    "$existing = (powercfg /list | Select-String 'Максимальная производительность|Ultimate Performance|e9a42b02-d5df-448d-aa00-03f14749eb61' | Select-Object -First 1); if ($existing -and $existing.Line -match '([0-9a-fA-F-]{36})') { powercfg /setactive $matches[1] } else { $out = powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61; if ($out -match '([0-9a-fA-F-]{36})') { powercfg /setactive $matches[1] } }",
                    "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e",
                    "$s = (powercfg /getactivescheme) 2>$null; $g = if ($s -match '([0-9a-fA-F-]{36})') { $matches[1] } else { '' }; $fn = if ($g) { (Get-ItemProperty -LiteralPath \"HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Power\\User\\PowerSchemes\\$g\" -Name 'FriendlyName' -ErrorAction SilentlyContinue).FriendlyName } else { '' }; [bool]($g -match '^e9a42b02' -or $s -match 'Максимальная производительность|Ultimate Performance' -or $fn -match 'Ultimate Performance|Максимальная производительность')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-multimedia-priority",
            Title = "Оптимизация системной отзывчивости для игр и мультимедиа",
            Description = "Устанавливает SystemResponsiveness = 10% и приоритет GPU/CPU для мультимедиа-задач.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["mmcss", "latency", "приоритет", "игры"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", RegistryDataType.DWord, 10, 20),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", RegistryDataType.DWord, 6, 2)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-background-apps",
            Title = "Запретить фоновую работу UWP-приложений",
            Description = "Отключает глобальный фоновый запуск приложений Microsoft Store, экономя RAM и CPU.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Moderate,
            Tags = ["background", "фон", "память", "uwp"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-mpo",
            Title = "Отключить Multi-Plane Overlay (MPO) для устранения мерцаний",
            Description = "Решает частую проблему подёргиваний, чёрных экранов и артефактов в играх/браузерах на NVIDIA и AMD.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["mpo", "nvidia", "amd", "мерцание", "dwm"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", RegistryDataType.DWord, 5, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-modern-standby-network",
            Title = "Отключить сетевую активность в режиме Modern Standby",
            Description = "Запрещает ноутбукам разряжаться и просыпаться по сети во время современного сна.",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["standby", "сон", "ноутбук", "батарея"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9", "DCSettingIndex", RegistryDataType.DWord, 0, null),
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9", "ACSettingIndex", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-vbs-memory-integrity",
            Title = "Отключить целостность памяти (HVCI / Memory Integrity)",
            Description = "Снижает накладные расходы виртуализации (HVCI) в играх, но ослабляет аппаратную защиту ядра от вредоносных драйверов.",
            Details = "ВНИМАНИЕ: некоторые античиты (например, Riot Vanguard на Windows 11) требуют включённый HVCI/VBS/TPM/Secure Boot.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Expert,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["hvci", "vbs", "fps", "изоляция ядра"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-animations",
            Title = "Отключить лишние анимации окон и меню",
            Description = "Делает открытие и сворачивание окон моментальным, снижая визуальную задержку.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["animations", "анимации", "быстродействие"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", RegistryDataType.String, "0", "1"),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-svchost-split-threshold",
            Title = "Оптимизировать объединение процессов svchost.exe (16+ ГБ ОЗУ)",
            Description = "Увеличивает порог SvcHostSplitThresholdInKB до 16 ГБ, заметно уменьшая число лишних фоновых процессов svchost.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["svchost", "ram", "память", "процессы"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", RegistryDataType.DWord, 16777216, 3670016)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-prefetcher",
            Title = "Отключить Prefetcher для быстрых NVMe SSD",
            Description = "Снижает лишние фоновые записи на SSD, отключая устаревшую предвыборку файлов Prefetch.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["prefetch", "ssd", "nvme", "диск"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", RegistryDataType.DWord, 0, 3)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-keyboard-fast-repeat",
            Title = "Ускорить отклик и скорость повтора клавиш клавиатуры",
            Description = "Устанавливает минимальную задержку перед повтором клавиш (KeyboardDelay = 0).",
            Category = TweakCategory.Performance,
            Subcategory = "Ввод и отклик",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresSignOut,
            Tags = ["keyboard", "клавиатура", "скорость", "ввод"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Control Panel\Keyboard", "KeyboardDelay", RegistryDataType.String, "0", "1")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-fullscreen-optimizations",
            Title = "Отключить полноэкранную оптимизацию (FSO) глобально",
            Description = "Принудительно отключает Fullscreen Optimizations, улучшая стабильность времени кадра (frametime) в ряде игр.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            Tags = ["fso", "fullscreen", "игры", "frametime"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", RegistryDataType.DWord, 2, 0),
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-win32-priority-foreground",
            Title = "Оптимальный приоритет активного окна (Win32PrioritySeparation = 0x26)",
            Description = "Настраивает короткие кванты планировщика CPU с повышенным приоритетом для активной игры или программы.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["cpu", "приоритет", "latency", "игры"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", RegistryDataType.DWord, 38, 2)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-power-throttling",
            Title = "Отключить троттлинг питания фоновых/активных процессов (PowerThrottling)",
            Description = "Запрещает Windows искусственно снижать частоту ядер для приложений (подходит для настольных ПК).",
            Details = "На гибридных CPU Intel (12-е поколение и новее с P+E ядрами) отключает EcoQoS; на ноутбуках ускоряет разряд батареи.",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["power throttling", "cpu", "частота", "питание"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-paging-executive",
            Title = "Держать ядро и драйверы в оперативной памяти (DisablePagingExecutive)",
            Description = "Запрещает выгрузку системных драйверов и кода ядра в файл подкачки (рекомендуется при 16+ ГБ ОЗУ).",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["ram", "ядро", "подкачка", "память"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "DisablePagingExecutive", RegistryDataType.DWord, 1, 0)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-usb-selective-suspend",
            Title = "Отключить энергосбережение USB (Selective Suspend)",
            Description = "Предотвращает засыпание и микро-фризы игровых мышей, клавиатур, гарнитур и USB-ЦАП.",
            Details = "Внимание для ноутбуков: отключает энергосбережение USB также от батареи (DC), что увеличивает расход заряда в простое и Modern Standby.",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["usb", "мышь", "питание", "задержка"],
            Operations =
            [
                new CommandOperation(
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0; powercfg /SETDCVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0; powercfg /SETACTIVE SCHEME_CURRENT",
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1; powercfg /SETDCVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1; powercfg /SETACTIVE SCHEME_CURRENT",
                    "$m = @(powercfg /qh SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 | Select-String '0x[0-9a-fA-F]{8}'); [bool]($m.Count -ge 2 -and $m[-2].Line -match '0x00000000')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-pcie-aspm",
            Title = "Отключить энергосбережение шины PCI Express (Link State Power Management)",
            Description = "Удерживает видеокарту и NVMe SSD на максимальной пропускной способности PCIe без пауз пробуждения.",
            Details = "На ноутбуках с Modern Standby (S0ix) отключение ASPM от батареи существенно увеличивает энергопотребление и нагрев.",
            Category = TweakCategory.Performance,
            Subcategory = "Питание",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["pcie", "gpu", "nvme", "питание"],
            Operations =
            [
                new CommandOperation(
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 0; powercfg /SETDCVALUEINDEX SCHEME_CURRENT 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 0; powercfg /SETACTIVE SCHEME_CURRENT",
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 1; powercfg /SETDCVALUEINDEX SCHEME_CURRENT 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 2; powercfg /SETACTIVE SCHEME_CURRENT",
                    "$m = @(powercfg /qh SCHEME_CURRENT 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 | Select-String '0x[0-9a-fA-F]{8}'); [bool]($m.Count -ge 2 -and $m[-2].Line -match '0x00000000')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-core-parking",
            Title = "Отключить парковку ядер процессора (100% активных ядер от сети)",
            Description = "Запрещает Windows отключать неиспользуемые ядра CPU (CPMINCORES = 100%), убирая микростаттеры в играх и DAW.",
            Details = "НЕ рекомендуется для AMD Ryzen 7900X3D/7950X3D/9950X3D (двухчиплетных X3D): их планировщик 3D V-Cache использует парковку не-X3D ядер для максимального FPS.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["cpu", "core parking", "парковка ядер", "игры", "аудио"],
            Operations =
            [
                new CommandOperation(
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 100; powercfg /SETACTIVE SCHEME_CURRENT",
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 5; powercfg /SETACTIVE SCHEME_CURRENT",
                    "$m = @(powercfg /qh SCHEME_CURRENT SUB_PROCESSOR CPMINCORES | Select-String '0x[0-9a-fA-F]{8}'); [bool]($m.Count -ge 2 -and $m[-2].Line -match '0x00000064')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-global-timer-resolution",
            Title = "Включить глобальное разрешение таймера в Windows 11",
            Description = "Устанавливает GlobalTimerResolutionRequests = 1, обеспечивая точный таймер для игр и мультимедиа.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            MinWindowsBuild = 22000,
            Tags = ["timer", "таймер", "frametime", "игры"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", RegistryDataType.DWord, 1, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-nvme-apst",
            Title = "Убрать задержку пробуждения NVMe SSD (Primary NVMe Idle Timeout = 0)",
            Description = "Не даёт NVMe-накопителю уходить в глубокий сон от сети, снижая задержки подгрузки текстур и файлов.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["nvme", "ssd", "диск", "apst"],
            Operations =
            [
                new CommandOperation(
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 0012ee47-9041-4b5d-9b77-535fba8b1442 d639518a-e56d-4345-8af2-b9f32fb26109 0; powercfg /SETACTIVE SCHEME_CURRENT",
                    "powercfg /SETACVALUEINDEX SCHEME_CURRENT 0012ee47-9041-4b5d-9b77-535fba8b1442 d639518a-e56d-4345-8af2-b9f32fb26109 100; powercfg /SETACTIVE SCHEME_CURRENT",
                    "$m = @(powercfg /qh SCHEME_CURRENT 0012ee47-9041-4b5d-9b77-535fba8b1442 d639518a-e56d-4345-8af2-b9f32fb26109 | Select-String '0x[0-9a-fA-F]{8}'); [bool]($m.Count -ge 2 -and $m[-2].Line -match '0x00000000')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-increase-icon-cache",
            Title = "Увеличить кэш иконок Проводника до 4096 КБ",
            Description = "Предотвращает мигание и перерисовку значков на рабочем столе и в больших папках.",
            Category = TweakCategory.Performance,
            Subcategory = "Отклик системы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresExplorerRestart,
            Tags = ["иконки", "кэш", "проводник"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "Max Cached Icons", RegistryDataType.String, "4096", "500")
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-ntfs-last-access",
            Title = "Отключить запись метки последнего доступа NTFS (DisableLastAccess)",
            Description = "Уменьшает количество лишних операций записи на SSD при чтении тысяч мелких файлов.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["ntfs", "ssd", "запись", "диск"],
            Operations =
            [
                new CommandOperation(
                    "fsutil behavior set disablelastaccess 1",
                    "fsutil behavior set disablelastaccess 2",
                    "[bool]((fsutil behavior query disablelastaccess | Out-String) -match '[:=]\\s*[13]\\b')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-ntfs-8dot3",
            Title = "Отключить генерацию коротких имён MS-DOS 8.3 на NTFS",
            Description = "Ускоряет создание и поиск файлов в директориях с большим числом объектов.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["ntfs", "8dot3", "файлы", "ускорение"],
            Operations =
            [
                new CommandOperation(
                    "fsutil behavior set disable8dot3 1",
                    "fsutil behavior set disable8dot3 2",
                    "[bool]((fsutil behavior query disable8dot3 | Out-String) -match '[:=]\\s*1\\b')",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-network-autodisconnect",
            Title = "Не отключать сетевые диски при простое (LanmanServer autodisconnect)",
            Description = "Сохраняет постоянное подключение к общим сетевым папкам без пауз переподключения.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["сетевые диски", "smb", "autodisconnect"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "autodisconnect", RegistryDataType.DWord, -1, 15)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-increase-gpu-tdr-delay",
            Title = "Увеличить таймаут восстановления видеодрайвера (TdrDelay = 10 сек)",
            Description = "Защищает от вылетов тяжёлых игр, Blender и Unreal при кратковременных пиковых нагрузках на GPU.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["gpu", "tdr", "видеокарта", "вылеты"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDelay", RegistryDataType.DWord, 10, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-superfetch-registry",
            Title = "Отключить предзагрузку Superfetch в параметрах памяти (Legacy)",
            Description = "Устанавливает устаревший параметр EnableSuperfetch = 0 (в Windows 10/11 фактически управляется службой SysMain).",
            Details = "Устаревший параметр реестра для старых версий Windows; для реального отключения используйте твик службы SysMain.",
            Category = TweakCategory.Performance,
            Subcategory = "Диск и память",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["superfetch", "ssd", "память"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnableSuperfetch", RegistryDataType.DWord, 0, null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-enable-windowed-games-opt",
            Title = "Включить оптимизацию для игр в окне (Flip Model / Auto HDR)",
            Description = "Активирует SwapEffectUpgradeEnable=1 для снижения задержки ввода и улучшения фреймтайма в DirectX 10/11 играх в оконном режиме без рамки.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Safe,
            MinWindowsBuild = 22621,
            Tags = ["игры", "flip model", "windowed", "directx", "latency"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings", RegistryDataType.String, "SwapEffectUpgradeEnable=1;", null)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-gameinput-telemetry",
            Title = "Отключить фоновый хук GameBar PresenceWriter",
            Description = "Отключает активацию компонента PresenceWriter, который периодически запускается в фоне при старте игр.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["gamebar", "presencewriter", "игры", "задержка"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\WindowsRuntime\ActivatableClassId\Windows.Gaming.GameBar.PresenceServer.Internal.PresenceWriter", "ActivationType", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-gpu-preemption",
            Title = "Отключить энергосберегающее вытеснение GPU (EnablePreemption = 0)",
            Description = "Отключает принудительное вытеснение задач видеокарты планировщиком Windows для более ровного 1% Low FPS.",
            Details = "Продвинутый твик: на некоторых ноутбуках и старых драйверах может вызывать микролаги рабочего стола; при необходимости легко откатывается.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            Tags = ["gpu", "preemption", "fps", "игры", "видеокарта"],
            Operations =
            [
                new RegistryOperation(RegistryHiveKind.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Scheduler", "EnablePreemption", RegistryDataType.DWord, 0, 1)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "perf-disable-dynamic-tick",
            Title = "Отключить Dynamic Tick ядра Windows (bcdedit)",
            Description = "Фиксирует системный таймер ядра (disabledynamictick yes) для более стабильного фреймтайма в соревновательных играх.",
            Details = "Экспертный твик для настольных игровых ПК: слегка повышает энергопотребление в простое, не рекомендуется для ноутбуков от батареи.",
            Category = TweakCategory.Performance,
            Subcategory = "Игры и графика",
            RiskLevel = TweakRiskLevel.Expert,
            ImpactFlags = TweakImpactFlags.RequiresAdmin | TweakImpactFlags.RequiresRestart,
            ExcludeFromStore = true,
            Tags = ["bcdedit", "dynamic tick", "таймер", "игры", "latency"],
            Operations =
            [
                new CommandOperation(
                    ApplyCommand: "bcdedit /set disabledynamictick yes",
                    RevertCommand: "bcdedit /deletevalue disabledynamictick",
                    DetectCommand: "bcdedit /enum {current}",
                    ExpectedAppliedOutput: "disabledynamictick",
                    UsePowerShell: false)
            ]
        };
    }
}
