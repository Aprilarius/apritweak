using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using Microsoft.Win32;

namespace ApriTweaker.Engine.Registry;

public sealed class WindowsRegistryAccessor : IRegistryAccessor
{
    public RegistryReadResult ReadValue(
        RegistryHiveKind hive,
        RegistryBitness view,
        string subKey,
        string valueName)
    {
        var (winHive, resolvedSubKey) = ResolveTarget(hive, subKey);
        using var baseKey = RegistryKey.OpenBaseKey(winHive, MapView(view));
        using var key = baseKey.OpenSubKey(resolvedSubKey, writable: false);
        if (key is null)
        {
            return new RegistryReadResult(false, null, null);
        }

        var value = key.GetValue(valueName, defaultValue: null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null)
        {
            return new RegistryReadResult(false, null, null);
        }

        var kind = key.GetValueKind(valueName);
        return new RegistryReadResult(true, MapDataType(kind), value);
    }

    public void WriteValue(
        RegistryHiveKind hive,
        RegistryBitness view,
        string subKey,
        string valueName,
        RegistryDataType dataType,
        object value)
    {
        var (winHive, resolvedSubKey) = ResolveTarget(hive, subKey);
        using var baseKey = RegistryKey.OpenBaseKey(winHive, MapView(view));
        using var key = baseKey.CreateSubKey(resolvedSubKey, writable: true)
            ?? throw new InvalidOperationException($"Unable to open or create registry key '{hive}\\{subKey}'.");

        var kind = MapValueKind(dataType);
        var normalized = NormalizeValue(dataType, value);
        key.SetValue(valueName, normalized, kind);
    }

    public void DeleteValue(
        RegistryHiveKind hive,
        RegistryBitness view,
        string subKey,
        string valueName)
    {
        var (winHive, resolvedSubKey) = ResolveTarget(hive, subKey);
        using var baseKey = RegistryKey.OpenBaseKey(winHive, MapView(view));
        using var key = baseKey.OpenSubKey(resolvedSubKey, writable: true);
        if (key is null)
        {
            return;
        }

        if (key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not null)
        {
            key.DeleteValue(valueName, throwOnMissingValue: false);
        }
    }

    private static (RegistryHive WinHive, string ResolvedSubKey) ResolveTarget(RegistryHiveKind hive, string subKey)
    {
        var cleanSubKey = subKey.TrimStart('\\');
        return hive switch
        {
            RegistryHiveKind.CurrentUser => (RegistryHive.CurrentUser, cleanSubKey),
            RegistryHiveKind.LocalMachine => (RegistryHive.LocalMachine, cleanSubKey),
            RegistryHiveKind.ClassesRoot => (RegistryHive.ClassesRoot, cleanSubKey),
            RegistryHiveKind.UsersDefault => (RegistryHive.Users, string.IsNullOrEmpty(cleanSubKey) ? ".DEFAULT" : $@".DEFAULT\{cleanSubKey}"),
            _ => throw new ArgumentOutOfRangeException(nameof(hive), hive, null)
        };
    }

    private static RegistryView MapView(RegistryBitness view) => view switch
    {
        RegistryBitness.Registry64 => RegistryView.Registry64,
        RegistryBitness.Registry32 => RegistryView.Registry32,
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, null)
    };

    private static RegistryValueKind MapValueKind(RegistryDataType dataType) => dataType switch
    {
        RegistryDataType.DWord => RegistryValueKind.DWord,
        RegistryDataType.QWord => RegistryValueKind.QWord,
        RegistryDataType.String => RegistryValueKind.String,
        RegistryDataType.ExpandString => RegistryValueKind.ExpandString,
        RegistryDataType.Binary => RegistryValueKind.Binary,
        RegistryDataType.MultiString => RegistryValueKind.MultiString,
        RegistryDataType.None => RegistryValueKind.None,
        _ => RegistryValueKind.String
    };

    private static RegistryDataType MapDataType(RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.DWord => RegistryDataType.DWord,
        RegistryValueKind.QWord => RegistryDataType.QWord,
        RegistryValueKind.ExpandString => RegistryDataType.ExpandString,
        RegistryValueKind.Binary => RegistryDataType.Binary,
        RegistryValueKind.MultiString => RegistryDataType.MultiString,
        RegistryValueKind.None => RegistryDataType.None,
        _ => RegistryDataType.String
    };

    private static object NormalizeValue(RegistryDataType dataType, object value) => dataType switch
    {
        RegistryDataType.DWord => RegistryValueParser.TryParseInt32(value, out var dw)
            ? dw
            : throw new ArgumentException($"Invalid DWord value '{value}'."),
        RegistryDataType.QWord => RegistryValueParser.TryParseInt64(value, out var qw)
            ? qw
            : throw new ArgumentException($"Invalid QWord value '{value}'."),
        RegistryDataType.Binary => RegistryValueParser.TryParseBinary(value, out var bytes)
            ? bytes
            : throw new ArgumentException($"Invalid Binary value '{value}'."),
        RegistryDataType.None => RegistryValueParser.TryParseBinary(value, out var rawBytes)
            ? rawBytes
            : throw new ArgumentException($"Invalid REG_NONE value '{value}'."),
        RegistryDataType.MultiString => value switch
        {
            string[] arr => arr,
            IEnumerable<string> seq => seq.ToArray(),
            string s => s.Split(["\r\n", "\n"], StringSplitOptions.None),
            _ => throw new ArgumentException($"Invalid MultiString value '{value}'.")
        },
        _ => RegistryValueParser.FormatInvariant(value)
    };
}
