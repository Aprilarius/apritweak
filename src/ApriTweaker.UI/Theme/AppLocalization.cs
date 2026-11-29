using System.Windows;

namespace ApriTweaker.UI.Theme;

public static class AppLocalization
{
    public static event Action<string>? LanguageChanged;
    public static string CurrentLanguage { get; private set; } = "ru";

    public static string Pick(string ru, string en) =>
        string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase) ? en : ru;

    public static void ApplyLanguage(string? languageCode, ResourceDictionary? resources = null)
    {
        var normalized = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        CurrentLanguage = normalized;

        var target = resources ?? Application.Current?.Resources;
        if (target is not null)
        {
            var uri = new Uri($"/ApriTweaker;component/Resources/Strings.{normalized}.xaml", UriKind.Relative);
            var dict = new ResourceDictionary { Source = uri };
            foreach (var key in dict.Keys)
            {
                target[key] = dict[key];
            }
        }

        LanguageChanged?.Invoke(normalized);
    }

    public static string Get(string key, string fallback)
    {
        var res = Application.Current?.Resources;
        if (res is not null && res.Contains(key) && res[key] is string s)
        {
            return s;
        }
        return fallback;
    }
}
