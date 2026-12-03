using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApriTweaker.Core.Services;

/// <summary>
/// Shared JSON serialization presets used across persistence and catalog services.
/// </summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    public static readonly JsonSerializerOptions IndentedWithEnums = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
    public static readonly JsonSerializerOptions CaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
}

/// <summary>
/// Shared security guards for command/service names, Defender tamper protection, and update URLs.
/// </summary>
public static partial class SecurityGuard
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^oem\d+\.inf$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex OemInfRegex();
    public static readonly string[] BlockedSecurityTokens =
    [
        "Windows Defender",
        "TamperProtection",
        "WinDefend",
        "WdFilter",
        "WdNisSvc",
        "WdBoot",
        "SecurityHealthService",
        "MDCoreSvc",
        "MpCmdRun",
        "DisableRealtimeMonitoring",
        "DisableAntiSpyware",
        "DisableBehaviorMonitoring",
        "DisableOnAccessProtection",
        "DisableIOAVProtection"
    ];

    public static readonly string[] BlockedServices =
    [
        "WinDefend",
        "WdNisSvc",
        "WdFilter",
        "WdBoot",
        "Sense",
        "SecurityHealthService",
        "MDCoreSvc",
        "wscsvc"
    ];

    public static bool ContainsBlockedSecurityToken(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var token in BlockedSecurityTokens)
        {
            if (text.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static bool IsBlockedServiceName(string? serviceName) =>
        !string.IsNullOrWhiteSpace(serviceName)
        && BlockedServices.Contains(serviceName.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string ValidateServiceName(string? serviceName)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            throw new ArgumentException("Service name cannot be empty.", nameof(serviceName));
        }

        var trimmed = serviceName.Trim();
        if (trimmed.Contains("..", StringComparison.Ordinal)
            || trimmed.IndexOfAny(['\\', '/', ';', '&', '|', '`', '$', '<', '>', '(', ')', '"', '\'', '\r', '\n', '\0']) >= 0)
        {
            throw new ArgumentException($"Unsafe characters in service name: {trimmed}", nameof(serviceName));
        }

        return trimmed;
    }

    public static bool IsAllowedReleaseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
               && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
               && uri.IsDefaultPort
               && string.IsNullOrEmpty(uri.UserInfo)
               && (uri.AbsolutePath.Equals("/Aprilarius/apritweak", StringComparison.OrdinalIgnoreCase)
                   || uri.AbsolutePath.StartsWith("/Aprilarius/apritweak/", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsValidHostOrIp(string? host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        var trimmed = host.Trim();
        if (trimmed.Length > 253) return false;
        if (System.Net.IPAddress.TryParse(trimmed, out _)) return true;
        return Uri.CheckHostName(trimmed) == UriHostNameType.Dns
               && !trimmed.StartsWith('-')
               && trimmed.IndexOfAny([' ', ';', '&', '|', '`', '$', '<', '>', '"', '\'', '\r', '\n', '\0']) < 0;
    }

    public static bool IsValidPort(int port) => port is >= 1 and <= 65535;

    public static bool IsValidOemInfName(string? publishedName)
    {
        if (string.IsNullOrWhiteSpace(publishedName)) return false;
        return OemInfRegex().IsMatch(publishedName.Trim());
    }
}

/// <summary>
/// Resolves canonical Windows system executable paths to avoid PATH hijacking.
/// </summary>
public static class SystemExecutablePaths
{
    public static string System32(string exeName)
    {
        var system32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        return string.IsNullOrWhiteSpace(system32) ? exeName : Path.Combine(system32, exeName);
    }

    public static string WindowsPowerShell() =>
        System32(Path.Combine("WindowsPowerShell", "v1.0", "powershell.exe"));

    public static string Winget()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            var candidate = Path.Combine(localAppData, "Microsoft", "WindowsApps", "winget.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        return "winget.exe";
    }

    public static string ResolveTrustedExecutable(string executable)
    {
        if (Path.IsPathRooted(executable))
        {
            return executable;
        }

        return executable.Trim().ToLowerInvariant() switch
        {
            "powershell" or "powershell.exe" => WindowsPowerShell(),
            "cmd" or "cmd.exe" => System32("cmd.exe"),
            "sc" or "sc.exe" => System32("sc.exe"),
            "powercfg" or "powercfg.exe" => System32("powercfg.exe"),
            "ipconfig" or "ipconfig.exe" => System32("ipconfig.exe"),
            "dism" or "dism.exe" => System32("dism.exe"),
            "shutdown" or "shutdown.exe" => System32("shutdown.exe"),
            "winget" or "winget.exe" => Winget(),
            _ => executable
        };
    }
}

/// <summary>
/// Culture-invariant registry value parsing and formatting helpers.
/// </summary>
public static class RegistryValueParser
{
    public static bool TryParseInt32(object? value, out int result)
    {
        switch (value)
        {
            case null: result = 0; return false;
            case int i: result = i; return true;
            case uint ui: result = unchecked((int)ui); return true;
            case long l: result = unchecked((int)l); return true;
            case ulong ul: result = unchecked((int)ul); return true;
            case short s: result = s; return true;
            case byte b: result = b; return true;
            case bool bo: result = bo ? 1 : 0; return true;
            default:
            {
                var trimmed = (value is string s ? s : Convert.ToString(value, CultureInfo.InvariantCulture))?.Trim();
                if (string.IsNullOrEmpty(trimmed)) { result = 0; return false; }
                if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    if (uint.TryParse(trimmed[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hexUi))
                    {
                        result = unchecked((int)hexUi);
                        return true;
                    }
                    result = 0;
                    return false;
                }
                if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedLong))
                {
                    result = unchecked((int)parsedLong);
                    return true;
                }
                if (ulong.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedULong))
                {
                    result = unchecked((int)parsedULong);
                    return true;
                }
                result = 0;
                return false;
            }
        }
    }

    public static bool TryParseInt64(object? value, out long result)
    {
        switch (value)
        {
            case null: result = 0; return false;
            case long l: result = l; return true;
            case ulong ul: result = unchecked((long)ul); return true;
            case int i: result = i; return true;
            case uint ui: result = ui; return true;
            case bool bo: result = bo ? 1L : 0L; return true;
            default:
            {
                var trimmed = (value is string s ? s : Convert.ToString(value, CultureInfo.InvariantCulture))?.Trim();
                if (string.IsNullOrEmpty(trimmed)) { result = 0; return false; }
                if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    if (ulong.TryParse(trimmed[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hexUl))
                    {
                        result = unchecked((long)hexUl);
                        return true;
                    }
                    result = 0;
                    return false;
                }
                if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
                {
                    return true;
                }
                if (ulong.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedUl))
                {
                    result = unchecked((long)parsedUl);
                    return true;
                }
                result = 0L;
                return false;
            }
        }
    }

    public static bool TryParseBinary(object? value, out byte[] bytes)
    {
        if (value is byte[] raw)
        {
            bytes = raw;
            return true;
        }

        if (value is string str)
        {
            var cleaned = str.Trim();
            if (cleaned.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned[2..];
            }
            cleaned = cleaned.Replace("-", "", StringComparison.Ordinal)
                             .Replace(",", "", StringComparison.Ordinal)
                             .Replace(" ", "", StringComparison.Ordinal);
            if (cleaned.Length == 0)
            {
                bytes = [];
                return true;
            }
            if (cleaned.Length % 2 == 0)
            {
                try
                {
                    bytes = Convert.FromHexString(cleaned);
                    return true;
                }
                catch (FormatException)
                {
                }
            }
            try
            {
                bytes = Convert.FromBase64String(str);
                return true;
            }
            catch (FormatException)
            {
            }
        }

        bytes = [];
        return false;
    }

    public static string FormatInvariant(object? value) => value switch
    {
        null => string.Empty,
        byte[] bytes => $"0x{Convert.ToHexString(bytes)}",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };
}
