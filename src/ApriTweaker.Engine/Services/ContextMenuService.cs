using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using Microsoft.Win32;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Enumerates and non-destructively toggles Explorer right-click context menu entries (Shell & ShellEx)
/// using Windows-native LegacyDisable and Shell Extensions\Blocked mechanisms.
/// </summary>
public sealed class ContextMenuService : IContextMenuService
{
    private const string BlockedShellExSubKey = @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked";

    private static readonly (RegistryHiveKind Hive, string SubKey, string Scope, string Kind)[] ScanTargets =
    [
        (RegistryHiveKind.CurrentUser, @"Software\Classes\*\shell", "Files (*)", "Shell"),
        (RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shell", "Files (*)", "Shell"),
        (RegistryHiveKind.CurrentUser, @"Software\Classes\Directory\shell", "Folders", "Shell"),
        (RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\Directory\shell", "Folders", "Shell"),
        (RegistryHiveKind.CurrentUser, @"Software\Classes\Directory\Background\shell", "Background", "Shell"),
        (RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\Directory\Background\shell", "Background", "Shell"),
        (RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\*\shellex\ContextMenuHandlers", "Files (*)", "ShellEx"),
        (RegistryHiveKind.LocalMachine, @"SOFTWARE\Classes\Directory\shellex\ContextMenuHandlers", "Folders", "ShellEx")
    ];

    private static readonly HashSet<string> BuiltInProtectedVerbs = new(StringComparer.OrdinalIgnoreCase)
    {
        "open", "openas", "opennewprocess", "opennewwindow", "edit", "print", "find", "explore", "cmd", "powershell", "properties"
    };

    private readonly IRegistryAccessor _registry;

    public ContextMenuService(IRegistryAccessor registry)
    {
        _registry = registry;
    }

    public Task<IReadOnlyList<ContextMenuEntry>> GetEntriesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<ContextMenuEntry>>(() =>
        {
            var blockedClsids = ReadBlockedShellExtensions();
            var list = new List<ContextMenuEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (hive, subKey, scope, kind) in ScanTargets)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var root = OpenBaseKey(hive);
                    using var parent = root.OpenSubKey(subKey, writable: false);
                    if (parent is null) continue;

                    foreach (var childName in parent.GetSubKeyNames())
                    {
                        if (BuiltInProtectedVerbs.Contains(childName)) continue;
                        var fullSubKey = $"{subKey}\\{childName}";
                        var dedupeKey = $"{hive}|{fullSubKey}";
                        if (!seen.Add(dedupeKey)) continue;

                        using var child = parent.OpenSubKey(childName, writable: false);
                        if (child is null) continue;

                        if (kind == "Shell")
                        {
                            var label = child.GetValue("MUIVerb")?.ToString();
                            if (string.IsNullOrWhiteSpace(label) || label.StartsWith('@')) label = childName;
                            var isDisabled = child.GetValue("LegacyDisable") is not null;
                            using var cmdKey = child.OpenSubKey("command", writable: false);
                            var cmd = cmdKey?.GetValue(null)?.ToString() ?? string.Empty;
                            list.Add(new ContextMenuEntry(label.Trim(), scope, kind, hive, fullSubKey, cmd, !isDisabled));
                        }
                        else
                        {
                            var clsid = child.GetValue(null)?.ToString()?.Trim() ?? string.Empty;
                            if (string.IsNullOrWhiteSpace(clsid) && childName.StartsWith('{')) clsid = childName;
                            if (!clsid.StartsWith('{')) continue;
                            var isDisabled = blockedClsids.Contains(clsid);
                            list.Add(new ContextMenuEntry(childName, scope, kind, hive, fullSubKey, clsid, !isDisabled));
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Skip unreadable registry branches
                }
            }

            return list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }, ct);
    }

    public Task<(bool Success, string Message)> SetEntryEnabledAsync(ContextMenuEntry entry, bool enabled, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (string.Equals(entry.Kind, "Shell", StringComparison.OrdinalIgnoreCase))
                {
                    if (enabled)
                    {
                        _registry.DeleteValue(entry.Hive, RegistryBitness.Registry64, entry.RegistryPath, "LegacyDisable");
                    }
                    else
                    {
                        _registry.WriteValue(entry.Hive, RegistryBitness.Registry64, entry.RegistryPath, "LegacyDisable", RegistryDataType.String, string.Empty);
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(entry.ClsidOrCommand) || !entry.ClsidOrCommand.StartsWith('{'))
                    {
                        return (false, "Invalid ShellEx CLSID.");
                    }

                    if (enabled)
                    {
                        _registry.DeleteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, BlockedShellExSubKey, entry.ClsidOrCommand);
                    }
                    else
                    {
                        _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, BlockedShellExSubKey, entry.ClsidOrCommand, RegistryDataType.String, entry.Name);
                    }
                }

                return (true, enabled
                    ? $"Пункт контекстного меню «{entry.Name}» включён."
                    : $"Пункт контекстного меню «{entry.Name}» скрыт (обратимо).");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }, ct);
    }

    private static HashSet<string> ReadBlockedShellExtensions()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var root = OpenBaseKey(RegistryHiveKind.CurrentUser);
            using var key = root.OpenSubKey(BlockedShellExSubKey, writable: false);
            if (key is null) return set;
            foreach (var name in key.GetValueNames())
            {
                if (!string.IsNullOrWhiteSpace(name)) set.Add(name.Trim());
            }
        }
        catch
        {
            // Ignore unreadable blocked list
        }
        return set;
    }

    private static RegistryKey OpenBaseKey(RegistryHiveKind hive) => hive switch
    {
        RegistryHiveKind.LocalMachine => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64),
        _ => RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)
    };
}
