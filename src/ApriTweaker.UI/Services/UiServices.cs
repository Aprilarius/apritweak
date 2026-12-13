using System.Diagnostics;
using System.Windows;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.UI.Theme;
using Microsoft.Win32;

namespace ApriTweaker.UI.Services;

public static class ShellLaunchHelper
{
    public static void OpenTarget(string? target, Action<string>? onError = null, bool requireHttps = false)
    {
        if (string.IsNullOrWhiteSpace(target)) return;
        if (requireHttps && !target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            onError?.Invoke(AppLocalization.Pick("Разрешены только HTTPS-ссылки.", "Only HTTPS URLs are permitted."));
            return;
        }

        try
        {
            using var _ = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            onError?.Invoke(ex.Message);
        }
    }
}

public sealed class NoOpComponentRestartService : IComponentRestartService
{
    public Task<IReadOnlyList<string>> RestartForTweaksAsync(IEnumerable<TweakDefinition> tweaks, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>([]);
}

public static class ComponentRestartHelper
{
    public static string FormatRestartedComponents(IReadOnlyList<string> components)
    {
        if (components.Count == 0) return string.Empty;
        var names = components.Select(code => code switch
        {
            "Explorer" => AppLocalization.Pick("Проводник", "Windows Explorer"),
            "StartSearch" => AppLocalization.Pick("Меню «Пуск» и Поиск", "Start & Search"),
            "DnsCache" => AppLocalization.Pick("DNS-кэш", "DNS Cache"),
            _ => code
        });
        return string.Join(", ", names);
    }
}

public interface IFileDialogService
{
    string? PickSaveJsonPath(string defaultFileName);
    string? PickOpenJsonPath();
    string? PickSavePs1Path(string defaultFileName);
    string? PickSaveCmdPath(string defaultFileName) => null;
    string? PickSaveTextPath(string defaultFileName) => null;
    string? PickOpenExePath() => null;
    string? PickThemePackagePath() => null;
    string? PickImagePath() => null;
    string? PickSaveZipPath(string defaultFileName) => null;
}

public sealed class WpfFileDialogService : IFileDialogService
{
    public string? PickSaveJsonPath(string defaultFileName) =>
        ShowSaveDialog(
            "ApriTweaker Profile (*.json)|*.json",
            ".json",
            defaultFileName,
            AppLocalization.Pick("Экспорт профиля твиков", "Export Tweak Profile"));

    public string? PickOpenJsonPath()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "ApriTweaker Profile (*.json)|*.json",
            DefaultExt = ".json",
            Title = AppLocalization.Pick("Импорт профиля твиков", "Import Tweak Profile")
        };
        return ShowOwned(dialog);
    }

    public string? PickSavePs1Path(string defaultFileName) =>
        ShowSaveDialog(
            "PowerShell Script (*.ps1)|*.ps1",
            ".ps1",
            defaultFileName,
            AppLocalization.Pick("Экспорт активных твиков в автономный PowerShell-скрипт", "Export Tweaks as Standalone PowerShell Script"));

    public string? PickSaveCmdPath(string defaultFileName) =>
        ShowSaveDialog(
            "Windows Command Script (*.cmd)|*.cmd",
            ".cmd",
            defaultFileName,
            AppLocalization.Pick("Экспорт настроенного скрипта Achilles (.cmd)", "Export Configured Achilles Script (.cmd)"));

    public string? PickSaveTextPath(string defaultFileName) =>
        ShowSaveDialog(
            "Text file (*.txt)|*.txt",
            ".txt",
            defaultFileName,
            AppLocalization.Pick("Сохранить текстовый файл", "Save Text File"));

    public string? PickOpenExePath()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Executable (*.exe)|*.exe",
            DefaultExt = ".exe",
            Title = AppLocalization.Pick("Выберите исполняемый файл (.exe)", "Select Executable (.exe)")
        };
        return ShowOwned(dialog);
    }

    public string? PickThemePackagePath()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Windows Theme or Archive (*.theme;*.zip)|*.theme;*.zip|Theme File (*.theme)|*.theme|ZIP Archive (*.zip)|*.zip",
            Title = AppLocalization.Pick("Импорт темы Windows (.theme или .zip)", "Import Windows Theme (.theme or .zip)")
        };
        return ShowOwned(dialog);
    }

    public string? PickImagePath()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Images (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            Title = AppLocalization.Pick("Выберите обои рабочего стола", "Select Desktop Wallpaper")
        };
        return ShowOwned(dialog);
    }

    public string? PickSaveZipPath(string defaultFileName) =>
        ShowSaveDialog(
            "Theme Package (*.zip)|*.zip",
            ".zip",
            defaultFileName,
            AppLocalization.Pick("Экспорт пакета темы (.zip)", "Export Theme Package (.zip)"));

    private static string? ShowSaveDialog(string filter, string defaultExt, string defaultFileName, string title)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            DefaultExt = defaultExt,
            FileName = defaultFileName,
            Title = title
        };
        return ShowOwned(dialog);
    }

    private static string? ShowOwned(FileDialog dialog)
    {
        var owner = Application.Current?.MainWindow;
        var ok = owner is not null && owner.IsLoaded ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return ok == true ? dialog.FileName : null;
    }
}
