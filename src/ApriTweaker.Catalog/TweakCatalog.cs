using ApriTweaker.Catalog.Providers;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Catalog;

public static class TweakCatalog
{
    private static readonly Lazy<IReadOnlyList<TweakDefinition>> BuiltInLazy = new(() =>
    {
        IEnumerable<TweakDefinition> all =
        [
            .. PrivacyTweaksProvider.GetTweaks(),
            .. AiAndDebloatTweaksProvider.GetTweaks(),
            .. InterfaceTweaksProvider.GetTweaks(),
            .. PerformanceAndGamingTweaksProvider.GetTweaks(),
            .. ServicesAndTasksTweaksProvider.GetTweaks(),
            .. NetworkSecuritySystemTweaksProvider.GetTweaks()
        ];
        return AppBuildInfo.IsStoreBuild
            ? all.Where(t => !t.ExcludeFromStore).ToList()
            : all.ToList();
    });

    private static IReadOnlyList<string> _customWarnings = [];
    public static IReadOnlyList<string> CustomLoadWarnings => Volatile.Read(ref _customWarnings);

    public static IReadOnlyList<TweakDefinition> GetBuiltIn() => BuiltInLazy.Value;

    public static IReadOnlyList<TweakDefinition> GetAll(string? customTweaksDirectory = null) =>
        GetAll(customTweaksDirectory, out _);

    public static IReadOnlyList<TweakDefinition> GetAll(string? customTweaksDirectory, out IReadOnlyList<string> warnings)
    {
        var builtIn = BuiltInLazy.Value;
        var (custom, loadedWarnings) = CustomTweakLoader.LoadFromDirectory(
            customTweaksDirectory,
            builtIn.Select(t => t.Id));
        warnings = loadedWarnings;
        Volatile.Write(ref _customWarnings, loadedWarnings);
        if (custom.Count == 0) return builtIn;
        return [.. builtIn, .. custom];
    }

    public static IReadOnlyList<TweakPreset> GetPresets(string languageCode = "ru")
    {
        if (!AppBuildInfo.IsStoreBuild)
        {
            return PresetsLazy.Value.Select(p => CatalogLocalization.LocalizePreset(p, languageCode)).ToList();
        }

        var availableIds = BuiltInLazy.Value.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return PresetsLazy.Value
            .Select(p =>
            {
                var localized = CatalogLocalization.LocalizePreset(p, languageCode);
                var filteredIds = localized.TweakIds.Where(id => availableIds.Contains(id)).ToList();
                return localized with { TweakIds = filteredIds };
            })
            .ToList();
    }

    private static readonly Lazy<IReadOnlyList<TweakPreset>> PresetsLazy = new(() =>
    [
        new TweakPreset(
            Id: "preset-clean-safe",
            Name: "Базовая гигиена",
            Description: "Безопасный набор: убирает рекламу, Bing-поиск, Copilot, включает расширения файлов и классическое меню.",
            AccentHint: "Emerald",
            MaxRisk: TweakRiskLevel.Safe,
            TweakIds:
            [
                "privacy-disable-advertising-id",
                "privacy-disable-tailored-experiences",
                "privacy-disable-explorer-search-history",
                "privacy-disable-search-highlights",
                "privacy-disable-windows-suggestions",
                "privacy-disable-silent-apps",
                "privacy-disable-welcome-experience",
                "ai-disable-copilot",
                "ai-disable-recall",
                "debloat-disable-start-recommended",
                "debloat-disable-onedrive-explorer-ad",
                "ui-classic-context-menu",
                "ui-show-file-extensions",
                "ui-explorer-open-this-pc",
                "ui-taskbar-end-task",
                "ui-disable-sticky-keys",
                "sys-enable-long-paths",
                "sys-prevent-auto-reboot-updates"
            ]),
        new TweakPreset(
            Id: "preset-privacy-max",
            Name: "Приватность и Анти-AI",
            Description: "Максимальное отключение телеметрии, AI-сервисов (Copilot/Recall/Edge/Paint/Notepad), задач CEIP и рекламы.",
            AccentHint: "Indigo",
            MaxRisk: TweakRiskLevel.Moderate,
            TweakIds:
            [
                "privacy-disable-telemetry",
                "privacy-disable-advertising-id",
                "privacy-disable-tailored-experiences",
                "privacy-disable-activity-history",
                "privacy-disable-bing-search",
                "privacy-disable-search-highlights",
                "privacy-disable-feedback",
                "privacy-disable-windows-suggestions",
                "privacy-disable-silent-apps",
                "privacy-disable-lockscreen-tips",
                "privacy-disable-language-list",
                "privacy-disable-app-launch-tracking",
                "privacy-disable-inking-typing",
                "privacy-disable-error-reporting",
                "ai-disable-copilot",
                "ai-disable-recall",
                "ai-disable-click-to-do",
                "ai-disable-edge-ai",
                "ai-disable-edge-bloat",
                "ai-disable-notepad-ai",
                "ai-disable-paint-ai",
                "svc-disable-diagtrack",
                "svc-disable-dmwappush",
                "svc-disable-wersvc",
                "task-disable-ceip-consolidator",
                "task-disable-appraiser",
                "net-disable-delivery-optimization-p2p"
            ]),
        new TweakPreset(
            Id: "preset-gaming-latency",
            Name: "Игровой режим и отклик",
            Description: "Оптимизация отклика мыши 1:1, Game Mode, HAGS, отключение GameDVR, фоновых UWP и сетевого троттлинга (без блокировки драйверов и SysMain).",
            AccentHint: "Coral",
            MaxRisk: TweakRiskLevel.Moderate,
            TweakIds:
            [
                "perf-enable-game-mode",
                "perf-enable-hags",
                "perf-disable-game-dvr",
                "perf-disable-mouse-acceleration",
                "perf-disable-startup-delay",
                "perf-fast-shutdown",
                "perf-multimedia-priority",
                "perf-win32-priority-foreground",
                "perf-disable-background-apps",
                "net-disable-network-throttling"
            ]),
        new TweakPreset(
            Id: "preset-minimalist-ui",
            Name: "Минимализм и Проводник",
            Description: "Чистый быстрый интерфейс: компактный Проводник, панель задач без лишних кнопок, без виджетов и анимаций.",
            AccentHint: "Violet",
            MaxRisk: TweakRiskLevel.Safe,
            TweakIds:
            [
                "ui-classic-context-menu",
                "ui-show-file-extensions",
                "ui-show-hidden-files",
                "ui-explorer-open-this-pc",
                "ui-explorer-compact-mode",
                "ui-hide-explorer-gallery",
                "ui-hide-explorer-home",
                "ui-taskbar-hide-search",
                "ui-taskbar-hide-taskview",
                "ui-taskbar-end-task",
                "ui-taskbar-last-active-click",
                "ui-enable-dark-mode",
                "ui-remove-shortcut-suffix",
                "ui-disable-aero-shake",
                "debloat-disable-widgets",
                "perf-disable-animations"
            ]),
        new TweakPreset(
            Id: "preset-security-hardening",
            Name: "Безопасность и защита (Hardening)",
            Description: "Блокировка SMBv1, LLMNR, WPAD, AutoRun, WSH-скриптов, защита Defender PUA и авто-DoH.",
            AccentHint: "Teal",
            MaxRisk: TweakRiskLevel.Moderate,
            TweakIds:
            [
                "sec-disable-smbv1",
                "sec-disable-autoplay",
                "sec-disable-autorun-policy",
                "sec-enable-controlled-folder-audit",
                "sec-disable-remote-assistance",
                "sec-disable-admin-shares",
                "sec-disable-script-host",
                "net-disable-llmnr",
                "net-disable-wpad",
                "net-enable-auto-doh",
                "svc-disable-remoteregistry"
            ]),
        new TweakPreset(
            Id: "preset-sysadmin-hardening",
            Name: "Сисадмин / Enterprise Hardening",
            Description: "Профессиональный профиль для админов: аудит 4688 и PowerShell 4104, защита WDigest/PrintNightmare/mDNS/RDP NLA, RegBack, подробный BSOD, sudo и отключение CLI-телеметрии.",
            AccentHint: "Amber",
            MaxRisk: TweakRiskLevel.Moderate,
            TweakIds:
            [
                "sys-enable-windows-sudo",
                "sys-enable-registry-backup",
                "sec-enable-process-cmdline-audit",
                "sec-enable-ps-scriptblock-logging",
                "sec-disable-wdigest-plaintext",
                "net-disable-mdns",
                "sec-restrict-printer-drivers-admin",
                "sec-restrict-anonymous-enumeration",
                "sec-disable-lm-hash",
                "sec-enable-rdp-nla",
                "sec-disable-rdp-password-saving",
                "sec-disable-arso-autologon",
                "sys-enable-bsod-detailed-params",
                "privacy-disable-dev-cli-telemetry",
                "sys-enable-long-paths",
                "ui-show-file-extensions"
            ])
    ]);
}
