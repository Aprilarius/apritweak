using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog.Providers;

internal static class ServicesAndTasksTweaksProvider
{
    public static IEnumerable<TweakDefinition> GetTweaks()
    {
        yield return new TweakDefinition
        {
            Id = "svc-disable-diagtrack",
            Title = "Отключить службу телеметрии DiagTrack",
            Description = "Останавливает и отключает службу «Connected User Experiences and Telemetry».",
            Category = TweakCategory.Services,
            Subcategory = "Службы телеметрии",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["diagtrack", "служба", "телеметрия"],
            Operations =
            [
                new ServiceOperation("DiagTrack", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-dmwappush",
            Title = "Отключить службу маршрутизации WAP (dmwappushservice)",
            Description = "Отключает сопутствующую службу push-сообщений телеметрии и MDM.",
            Category = TweakCategory.Services,
            Subcategory = "Службы телеметрии",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["dmwappushservice", "телеметрия", "служба"],
            Operations =
            [
                new ServiceOperation("dmwappushservice", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-sysmain",
            Title = "Отключить службу SysMain (Superfetch)",
            Description = "Отключает агрессивное предзагрузочное кэширование в RAM. На быстрых NVMe SSD часто снижает фоновую нагрузку на диск.",
            Category = TweakCategory.Services,
            Subcategory = "Системные службы",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["sysmain", "superfetch", "ssd", "диск"],
            Operations =
            [
                new ServiceOperation("SysMain", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-mapsbroker",
            Title = "Отключить диспетчер загруженных карт (MapsBroker)",
            Description = "Отключает фоновую службу обновления автономных карт Windows.",
            Category = TweakCategory.Services,
            Subcategory = "Некритичные службы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["maps", "карты", "служба"],
            Operations =
            [
                new ServiceOperation("MapsBroker", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-retaildemo",
            Title = "Отключить службу демонстрационного режима (RetailDemo)",
            Description = "Отключает службу магазинного демо-режима Windows.",
            Category = TweakCategory.Services,
            Subcategory = "Некритичные службы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["retaildemo", "демо", "служба"],
            Operations =
            [
                new ServiceOperation("RetailDemo", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-fax",
            Title = "Отключить службу факсов (Fax)",
            Description = "Отключает устаревшую службу работы с факсами, если вы её не используете.",
            Category = TweakCategory.Services,
            Subcategory = "Некритичные службы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["fax", "факс", "служба"],
            Operations =
            [
                new ServiceOperation("Fax", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-wersvc",
            Title = "Отключить службу регистрации ошибок Windows (WerSvc)",
            Description = "Отключает фоновую службу сбора и отправки отчётов о сбоях.",
            Category = TweakCategory.Services,
            Subcategory = "Службы телеметрии",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wersvc", "ошибки", "служба"],
            Operations =
            [
                new ServiceOperation("WerSvc", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-remoteregistry",
            Title = "Отключить службу удалённого реестра (RemoteRegistry)",
            Description = "Повышает безопасность, запрещая удалённое изменение реестра по сети.",
            Category = TweakCategory.Services,
            Subcategory = "Безопасность служб",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["remoteregistry", "безопасность", "реестр"],
            Operations =
            [
                new ServiceOperation("RemoteRegistry", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-wsearch",
            Title = "Отключить службу индексирования поиска (Windows Search)",
            Description = "Снижает фоновую активность диска, но поиск файлов в Проводнике, Пуске и классическом Outlook станет медленнее или перестанет работать.",
            Category = TweakCategory.Services,
            Subcategory = "Системные службы",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wsearch", "индексация", "поиск", "диск"],
            Operations =
            [
                new ServiceOperation("WSearch", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-xbox-services",
            Title = "Отключить службы Xbox (если не играете в Xbox/Game Pass)",
            Description = "Переводит службы XblAuthManager, XblGameSave и XboxNetApiSvc в состояние Disabled.",
            Details = "По умолчанию эти службы имеют запуск Manual (в простое не расходуют RAM/CPU), но их отключение ломает вход в Xbox, Game Pass и мультиплеер игр Microsoft Store.",
            Category = TweakCategory.Services,
            Subcategory = "Игровые службы",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["xbox", "gamepass", "службы"],
            Operations =
            [
                new ServiceOperation("XblAuthManager", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual),
                new ServiceOperation("XblGameSave", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual),
                new ServiceOperation("XboxNetApiSvc", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "task-disable-ceip-consolidator",
            Title = "Отключить задачи CEIP телеметрии (Consolidator и UsbCeip)",
            Description = "Отключает фоновые задачи программы улучшения качества ПО (Customer Experience Improvement Program).",
            Category = TweakCategory.Services,
            Subcategory = "Планировщик задач",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["ceip", "задачи", "телеметрия", "планировщик"],
            Operations =
            [
                new ScheduledTaskOperation(@"\Microsoft\Windows\Customer Experience Improvement Program\", "Consolidator", DisableOnApply: true),
                new ScheduledTaskOperation(@"\Microsoft\Windows\Customer Experience Improvement Program\", "UsbCeip", DisableOnApply: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "task-disable-appraiser",
            Title = "Отключить задачу диагностики совместимости (Microsoft Compatibility Appraiser)",
            Description = "Отключает тяжёлую фоновую задачу сканирования диска и приложений для телеметрии совместимости.",
            Category = TweakCategory.Services,
            Subcategory = "Планировщик задач",
            RiskLevel = TweakRiskLevel.Moderate,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["appraiser", "диск", "задачи", "телеметрия"],
            Operations =
            [
                new CommandOperation(
                    "$tp = '\\Microsoft\\Windows\\Application Experience\\'; foreach ($tn in @('Microsoft Compatibility Appraiser', 'Microsoft Compatibility Appraiser Exp')) { if (Get-ScheduledTask -TaskPath $tp -TaskName $tn -ErrorAction SilentlyContinue) { Disable-ScheduledTask -TaskPath $tp -TaskName $tn -ErrorAction SilentlyContinue | Out-Null } }",
                    "$tp = '\\Microsoft\\Windows\\Application Experience\\'; foreach ($tn in @('Microsoft Compatibility Appraiser', 'Microsoft Compatibility Appraiser Exp')) { if (Get-ScheduledTask -TaskPath $tp -TaskName $tn -ErrorAction SilentlyContinue) { Enable-ScheduledTask -TaskPath $tp -TaskName $tn -ErrorAction SilentlyContinue | Out-Null } }",
                    "$tp = '\\Microsoft\\Windows\\Application Experience\\'; $tasks = @('Microsoft Compatibility Appraiser', 'Microsoft Compatibility Appraiser Exp') | ForEach-Object { Get-ScheduledTask -TaskPath $tp -TaskName $_ -ErrorAction SilentlyContinue } | Where-Object { $null -ne $_ }; ($tasks.Count -gt 0 -and @($tasks | Where-Object { $_.State -ne 'Disabled' }).Count -eq 0)",
                    "True",
                    UsePowerShell: true)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-print-spooler",
            Title = "Отключить диспетчер печати (Spooler) если нет принтера",
            Description = "Останавливает службу печати, освобождая память и закрывая уязвимости Spooler (также отключает Microsoft Print to PDF и XPS).",
            Category = TweakCategory.Services,
            Subcategory = "Некритичные службы",
            RiskLevel = TweakRiskLevel.Advanced,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["spooler", "принтер", "печать", "служба"],
            Operations =
            [
                new ServiceOperation("Spooler", ServiceStartModeValue.Disabled, ServiceStartModeValue.Automatic)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-phone-svc",
            Title = "Отключить службу телефона (PhoneSvc)",
            Description = "Отключает службу управления телефонией на настольном ПК.",
            Category = TweakCategory.Services,
            Subcategory = "Некритичные службы",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["phonesvc", "телефон", "служба"],
            Operations =
            [
                new ServiceOperation("PhoneSvc", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };

        yield return new TweakDefinition
        {
            Id = "svc-disable-wisvc",
            Title = "Отключить службу программы оценки Windows (wisvc)",
            Description = "Отключает службу Windows Insider Service, если вы не участвуете в бета-тестировании.",
            Category = TweakCategory.Services,
            Subcategory = "Службы телеметрии",
            RiskLevel = TweakRiskLevel.Safe,
            ImpactFlags = TweakImpactFlags.RequiresAdmin,
            Tags = ["wisvc", "insider", "служба"],
            Operations =
            [
                new ServiceOperation("wisvc", ServiceStartModeValue.Disabled, ServiceStartModeValue.Manual)
            ]
        };
    }
}
