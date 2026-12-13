using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ApriTweaker.Core.Enums;

namespace ApriTweaker.UI.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var flag = value is bool b && b;
        if (Invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility.Visible ^ Invert;
}

public sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var hasText = value is string s && !string.IsNullOrWhiteSpace(s);
        var invert = string.Equals(parameter?.ToString(), "invert", StringComparison.OrdinalIgnoreCase);
        if (invert) hasText = !hasText;
        return hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class ColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Color c)
        {
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            return brush;
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class RiskLevelToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is TweakRiskLevel risk ? risk switch
        {
            TweakRiskLevel.Safe => ApriTweaker.UI.Theme.AppLocalization.Get("S_RiskSafe", "Безопасно"),
            TweakRiskLevel.Moderate => ApriTweaker.UI.Theme.AppLocalization.Get("S_RiskModerate", "Умеренный"),
            TweakRiskLevel.Advanced => ApriTweaker.UI.Theme.AppLocalization.Get("S_RiskAdvanced", "Продвинутый"),
            TweakRiskLevel.Expert => ApriTweaker.UI.Theme.AppLocalization.Get("S_RiskExpert", "Эксперт"),
            _ => risk.ToString()
        } : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class AuditActionToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is AuditAction action ? action switch
        {
            AuditAction.Apply => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditApply", "Применение"),
            AuditAction.Revert => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditRevert", "Откат"),
            AuditAction.RestorePoint => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditRestorePoint", "Точка восстановления"),
            AuditAction.PresetApply => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditPresetApply", "Пресет"),
            AuditAction.ProfileImport => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditProfileImport", "Импорт профиля"),
            AuditAction.Error => ApriTweaker.UI.Theme.AppLocalization.Get("S_AuditError", "Ошибка"),
            _ => action.ToString()
        } : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SystemLabelToLocalizedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string s || string.IsNullOrEmpty(s)) return string.Empty;
        var isEn = string.Equals(ApriTweaker.UI.Theme.AppLocalization.CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        if (!isEn) return s;

        return s switch
        {
            "Игры / Xbox" => "Gaming / Xbox",
            "Bloat / AI / Реклама" => "Bloat / AI / Ads",
            "Системный компонент" => "System Component",
            "Приложение" => "App",
            "Система (x64)" => "System (x64)",
            "Система (x86)" => "System (x86)",
            "Пользователь" => "User",
            "Пользовательский (HKCU)" => "User (HKCU)",
            "Машина (HKLM x64)" => "Machine (HKLM x64)",
            "Машина (HKLM x86)" => "Machine (HKLM x86)",
            "Папка автозагрузки" => "Startup Folder",
            "Система" => "System",
            _ => TranslateCompositeSystemLabel(s)
        };
    }

    private static string TranslateCompositeSystemLabel(string s)
    {
        var replaced = s
            .Replace(" д ", " d ", StringComparison.Ordinal)
            .Replace(" ч ", " h ", StringComparison.Ordinal)
            .Replace(" ГБ / ", " GB / ", StringComparison.Ordinal)
            .Replace(" ГБ", " GB", StringComparison.Ordinal);

        return replaced.EndsWith(" м", StringComparison.Ordinal)
            ? replaced[..^2] + " m"
            : replaced;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class TweakStateToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is TweakState state ? state switch
        {
            TweakState.Applied => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusApplied", "Применено"),
            TweakState.Default => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusDefault", "По умолчанию"),
            TweakState.Custom => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusCustom", "Изменено вручную"),
            TweakState.Unsupported => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusUnsupported", "Не поддерживается"),
            TweakState.Error => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusError", "Ошибка"),
            _ => ApriTweaker.UI.Theme.AppLocalization.Get("S_StatusChecking", "Проверка...")
        } : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class EqualityToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Equals(value, parameter);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class EqualityToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Equals(value, parameter) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class CategoryToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is TweakCategory cat ? cat switch
        {
            TweakCategory.Privacy => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatPrivacy", "Приватность"),
            TweakCategory.AiAndDebloat => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatAiDebloat", "AI и Деблоат"),
            TweakCategory.Interface => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatInterface", "Интерфейс"),
            TweakCategory.Performance => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatPerformance", "Производительность"),
            TweakCategory.Services => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatServices", "Службы и задачи"),
            TweakCategory.Network => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatNetwork", "Сеть"),
            TweakCategory.Security => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatSecurity", "Безопасность"),
            TweakCategory.System => ApriTweaker.UI.Theme.AppLocalization.Get("S_CatSystem", "Система"),
            _ => cat.ToString()
        } : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}


/// <summary>
/// Loads wallpaper thumbnails with BitmapCacheOption.OnLoad and DecodePixelWidth=360
/// so files are never locked on disk and 4K wallpapers do not inflate memory usage.
/// </summary>
public sealed class ThumbnailImageConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
            return null;

        try
        {
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 360;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
