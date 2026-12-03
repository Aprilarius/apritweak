using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public enum DefenderSettingsTab
{
    AchillesMethod,
    Defendnot,
    DefenderRemover
}

public sealed partial class AchillesActionItemViewModel : ObservableObject
{
    public string KeyCode { get; }
    public string TitleRu { get; }
    public string TitleEn { get; }
    public string DescriptionRu { get; }
    public string DescriptionEn { get; }
    public bool RequiresViewBlock { get; }

    public string Title => AppLocalization.Pick(TitleRu, TitleEn);
    public string Description => AppLocalization.Pick(DescriptionRu, DescriptionEn);
    public string KeyBadge => $"[{KeyCode}]";

    public AchillesActionItemViewModel(
        string keyCode,
        string titleRu,
        string titleEn,
        string descriptionRu,
        string descriptionEn,
        bool requiresViewBlock = false)
    {
        KeyCode = keyCode;
        TitleRu = titleRu;
        TitleEn = titleEn;
        DescriptionRu = descriptionRu;
        DescriptionEn = descriptionEn;
        RequiresViewBlock = requiresViewBlock;
    }

    public void NotifyLocalizedChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
    }
}

public sealed partial class DefenderSettingsViewModel : ObservableObject
{
    private const string EmbeddedScriptResourceName = "ApriTweaker.UI.Resources.Scripts.AchillesScript.cmd";
    public const string DefendnotRepoUrl = "https://github.com/es3n1n/defendnot";
    public const string DefenderRemoverRepoUrl = "https://github.com/ionuttbara/windows-defender-remover";

    private readonly IFileDialogService _fileDialogs;
    private readonly Action<string, string?, Action?> _showSnackbar;

    [ObservableProperty]
    private DefenderSettingsTab _activeTab = DefenderSettingsTab.AchillesMethod;

    [ObservableProperty]
    private bool _isLaunching;

    // Defendnot options
    [ObservableProperty]
    private string _defendnotAvName = "ApriTweaker Shield";

    [ObservableProperty]
    private bool _defendnotSilent = true;

    [ObservableProperty]
    private bool _defendnotDisableAutorun;

    [ObservableProperty]
    private bool _defendnotAutorunAsUser;

    [ObservableProperty]
    private bool _defendnotFirewall;

    public ObservableCollection<AchillesActionItemViewModel> VisibleActions { get; } = [];
    public ObservableCollection<AchillesActionItemViewModel> RemoverActions { get; } = [];

    public string ScriptVersionLabel => "AchillesScript v3.9.0";

    public DefenderSettingsViewModel(
        IFileDialogService fileDialogs,
        Action<string, string?, Action?> showSnackbar)
    {
        _fileDialogs = fileDialogs;
        _showSnackbar = showSnackbar;
        InitActions();
        InitRemoverActions();
    }

    private void InitActions()
    {
        VisibleActions.Add(new("1",
            "Групповые политики",
            "Group Policies",
            "Отключение Defender через политики Windows (без отключения служб и драйверов).",
            "Disable Defender via Windows Group Policies without touching services or drivers."));

        VisibleActions.Add(new("2",
            "Групповые политики + Настройки реестра",
            "Group Policies + Registry Settings",
            "Политики Defender, SmartScreen и параметры реестра.",
            "Defender policies, SmartScreen, and registry settings."));

        VisibleActions.Add(new("3",
            "Политики + Настройки + Службы и драйверы",
            "Policies + Registry + Services & Drivers",
            "Полное отключение служб (WinDefend, WdFilter и др.) и драйверов.",
            "Full disablement including Defender services (WinDefend, WdFilter, etc.) and drivers."));

        VisibleActions.Add(new("4",
            "Политики + Настройки + Службы + Блокировка запуска",
            "Policies + Settings + Services + Block launch",
            "Максимальный режим с блокировкой запуска компонентов (включает ViewBlock=1).",
            "Maximum mode with component launch blocking (enables ViewBlock=1).",
            requiresViewBlock: true));
    }

    private void InitRemoverActions()
    {
        RemoverActions.Add(new("Y",
            "Удалить Windows Defender и все компоненты безопасности",
            "Remove Windows Defender & All Security Components",
            "Полное удаление Defender, SmartScreen, Security App (SecHealthUI) и UAC/Mitigations.",
            "Full removal of Defender, SmartScreen, Windows Security app (SecHealthUI), and mitigations."));

        RemoverActions.Add(new("A",
            "Удалить только антивирус Windows Defender",
            "Remove Windows Defender Antivirus Only",
            "Удаляет службы и драйверы антивируса Defender, сохраняя системные политики UAC.",
            "Removes Defender antivirus services and drivers while preserving UAC system policies."));

        RemoverActions.Add(new("S",
            "Удалить только Security Mitigations (VBS / Exploit Guard)",
            "Remove Security Mitigations Only (VBS / Exploit Guard)",
            "Отключает/удаляет аппаратные и программные ограничения (VBS, Exploit Guard, SmartScreen).",
            "Removes/disables security mitigations (VBS, Exploit Guard, SmartScreen)."));
    }

    public string BuildConfiguredScript(bool enableViewBlock = false)
    {
        var raw = ReadEmbeddedScript();
        if (!enableViewBlock)
        {
            return raw;
        }

        var lines = raw.Split(["\r\n", "\n"], StringSplitOptions.None);
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (ViewBlockRegex().IsMatch(trimmed))
            {
                lines[i] = "set ViewBlock=1";
                break;
            }
        }
        return string.Join("\r\n", lines);
    }

    [GeneratedRegex(@"^(?:::)?\s*Set\s+ViewBlock\s*=\s*1\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ViewBlockRegex();

    public string BuildDefendnotPowerShellCommand(bool disable)
    {
        if (disable)
        {
            return "try { & ([ScriptBlock]::Create((irm https://dnot.sh/))) --disable } catch { Write-Host $_ -ForegroundColor Red; Read-Host 'Press Enter to close' }";
        }

        var args = new List<string>();
        if (!string.IsNullOrWhiteSpace(DefendnotAvName))
        {
            var safeName = PowerShellHelper.EscapeSingleQuoted(DefendnotAvName.Trim());
            args.Add($"--name '{safeName}'");
        }
        if (DefendnotSilent) args.Add("--silent");
        if (DefendnotDisableAutorun) args.Add("--disable-autorun");
        if (DefendnotAutorunAsUser) args.Add("--autorun-as-user");
        if (DefendnotFirewall) args.Add("--firewall");

        var argSuffix = args.Count > 0 ? " " + string.Join(" ", args) : string.Empty;
        return $"try {{ & ([ScriptBlock]::Create((irm https://dnot.sh/))){argSuffix} }} catch {{ Write-Host $_ -ForegroundColor Red; Read-Host 'Press Enter to close' }}";
    }

    private static string ReadEmbeddedScript()
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(EmbeddedScriptResourceName)
            ?? throw new InvalidOperationException("Embedded AchillesScript.cmd resource was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    [RelayCommand]
    private void SelectTab(DefenderSettingsTab tab) => ActiveTab = tab;

    [RelayCommand]
    private async Task ExportConfiguredScriptAsync()
    {
        var path = _fileDialogs.PickSaveCmdPath("AchillesScript.cmd");
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            await File.WriteAllTextAsync(path, BuildConfiguredScript(enableViewBlock: true), new UTF8Encoding(false));
            _showSnackbar(
                AppLocalization.Pick($"Скрипт сохранён: {Path.GetFileName(path)}", $"Script exported: {Path.GetFileName(path)}"),
                null,
                null);
        }
        catch (Exception ex)
        {
            _showSnackbar(
                AppLocalization.Pick($"Ошибка экспорта скрипта: {ex.Message}", $"Failed to export script: {ex.Message}"),
                null,
                null);
        }
    }

    [RelayCommand]
    private async Task LaunchAchillesInteractiveAsync(AchillesActionItemViewModel? action)
    {
        if (IsLaunching) return;
        IsLaunching = true;
        try
        {
            var tempDir = Path.Combine(AppDataPaths.GetRootDirectory(), "Temp", $"Achilles_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var scriptPath = Path.Combine(tempDir, "AchillesScript.cmd");
            var enableViewBlock = action?.RequiresViewBlock ?? true;
            await File.WriteAllTextAsync(scriptPath, BuildConfiguredScript(enableViewBlock), new UTF8Encoding(false));

            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                Arguments = $"/c \"\"{scriptPath}\"\"",
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = tempDir
            };
            using var _ = Process.Start(psi);

            var hint = action is not null
                ? AppLocalization.Pick(
                    $"Открыт AchillesScript. Выберите пункт {action.KeyBadge} — {action.Title}.",
                    $"AchillesScript launched. Select option {action.KeyBadge} — {action.Title}.")
                : AppLocalization.Pick(
                    "Открыта консоль AchillesScript.",
                    "AchillesScript console launched.");
            _showSnackbar(hint, null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(
                AppLocalization.Pick($"Не удалось запустить AchillesScript: {ex.Message}", $"Failed to launch AchillesScript: {ex.Message}"),
                null,
                null);
        }
        finally
        {
            IsLaunching = false;
        }
    }

    [RelayCommand]
    private void RunDefendnot(bool disable)
    {
        try
        {
            var psCmd = BuildDefendnotPowerShellCommand(disable);
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psCmd));
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                UseShellExecute = true,
                Verb = "runas"
            };
            using var _ = Process.Start(psi);
            _showSnackbar(
                disable
                    ? AppLocalization.Pick("Запущено отключение Defendnot (--disable).", "Launched Defendnot removal (--disable).")
                    : AppLocalization.Pick("Запущен Defendnot (регистрация WSC).", "Launched Defendnot (WSC registration)."),
                null,
                null);
        }
        catch (Exception ex)
        {
            _showSnackbar(
                AppLocalization.Pick($"Не удалось запустить Defendnot: {ex.Message}", $"Failed to launch Defendnot: {ex.Message}"),
                null,
                null);
        }
    }

    [RelayCommand]
    private void LaunchDefenderRemover(AchillesActionItemViewModel? action)
    {
        try
        {
            var key = action?.KeyCode ?? "Y";
            var psScript =
                "$ErrorActionPreference = 'Stop'\n" +
                "Write-Host 'Downloading ionuttbara/windows-defender-remover...' -ForegroundColor Cyan\n" +
                "$workDir = Join-Path $env:LOCALAPPDATA ('ApriTweaker\\Temp\\DefRemover_' + [Guid]::NewGuid().ToString('N'))\n" +
                "New-Item -Path $workDir -ItemType Directory -Force | Out-Null\n" +
                "$tmp = Join-Path $workDir 'Script_Run.bat'\n" +
                "try {\n" +
                "    Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/ionuttbara/windows-defender-remover/main/Script_Run.bat' -OutFile $tmp -UseBasicParsing -ErrorAction Stop\n" +
                $"    Write-Host 'Selected mode: [{key}]' -ForegroundColor Yellow\n" +
                "    & $tmp\n" +
                "} finally {\n" +
                "    Remove-Item -LiteralPath $workDir -Recurse -Force -ErrorAction SilentlyContinue\n" +
                "}";
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -NoExit -EncodedCommand {encoded}",
                UseShellExecute = true,
                Verb = "runas"
            };
            using var _ = Process.Start(psi);
            _showSnackbar(
                AppLocalization.Pick(
                    $"Запущен Defender Remover. Выберите в консоли [{key}].",
                    $"Defender Remover launched. Select [{key}] in the console."),
                null,
                null);
        }
        catch (Exception ex)
        {
            _showSnackbar(
                AppLocalization.Pick($"Не удалось запустить Defender Remover: {ex.Message}", $"Failed to launch Defender Remover: {ex.Message}"),
                null,
                null);
        }
    }

    [RelayCommand]
    private void OpenExternalRepo(string? url) =>
        ShellLaunchHelper.OpenTarget(url, msg => _showSnackbar(msg, null, null), requireHttps: true);

    public void RefreshLocalizedText()
    {
        foreach (var a in VisibleActions) a.NotifyLocalizedChanged();
        foreach (var r in RemoverActions) r.NotifyLocalizedChanged();
    }
}
