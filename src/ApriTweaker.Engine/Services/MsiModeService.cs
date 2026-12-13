using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using Microsoft.Win32;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Enumerates PCIe GPU/NIC/Audio/Storage devices supporting Message Signaled Interrupts (MSI-Mode)
/// and toggles MSISupported safely. Disabled in Microsoft Store Edition.
/// </summary>
public sealed class MsiModeService : IMsiModeService
{
    private const string PciEnumRoot = @"SYSTEM\CurrentControlSet\Enum\PCI";
    private readonly IRegistryAccessor _registry;

    public MsiModeService(IRegistryAccessor registry)
    {
        _registry = registry;
    }

    public Task<IReadOnlyList<PciMsiDevice>> GetPciDevicesAsync(CancellationToken ct = default)
    {
        if (AppBuildInfo.IsStoreBuild)
            return Task.FromResult<IReadOnlyList<PciMsiDevice>>([]);

        return Task.Run<IReadOnlyList<PciMsiDevice>>(() =>
        {
            var results = new List<PciMsiDevice>();
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var pciRoot = hklm.OpenSubKey(PciEnumRoot, writable: false);
                if (pciRoot is null) return results;

                foreach (var vendorDev in pciRoot.GetSubKeyNames())
                {
                    ct.ThrowIfCancellationRequested();
                    using var devKey = pciRoot.OpenSubKey(vendorDev, writable: false);
                    if (devKey is null) continue;

                    foreach (var instance in devKey.GetSubKeyNames())
                    {
                        using var instKey = devKey.OpenSubKey(instance, writable: false);
                        if (instKey is null) continue;

                        var cls = instKey.GetValue("Class")?.ToString() ?? string.Empty;
                        var category = MapCategory(cls);
                        if (category is null) continue;

                        const string msiSuffix = @"Device Parameters\Interrupt Management\MessageSignaledInterruptProperties";
                        using var msiKey = instKey.OpenSubKey(msiSuffix, writable: false);
                        if (msiKey is null) continue;

                        var rawDesc = instKey.GetValue("FriendlyName")?.ToString()
                                      ?? instKey.GetValue("DeviceDesc")?.ToString()
                                      ?? vendorDev;
                        var semiIdx = rawDesc.LastIndexOf(';');
                        var cleanName = semiIdx >= 0 && semiIdx + 1 < rawDesc.Length ? rawDesc[(semiIdx + 1)..].Trim() : rawDesc.Trim();

                        var msiVal = msiKey.GetValue("MSISupported");
                        var isSupported = msiVal is int i ? i == 1 : int.TryParse(msiVal?.ToString(), out var p) && p == 1;
                        var fullSubKey = $@"{PciEnumRoot}\{vendorDev}\{instance}\{msiSuffix}";

                        results.Add(new PciMsiDevice(cleanName, category, $@"PCI\{vendorDev}\{instance}", fullSubKey, isSupported));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Ignore restricted registry entries
            }

            return results.OrderBy(d => d.Category).ThenBy(d => d.DeviceName, StringComparer.OrdinalIgnoreCase).ToList();
        }, ct);
    }

    public Task<(bool Success, string Message)> SetMsiSupportedAsync(PciMsiDevice device, bool enable, CancellationToken ct = default)
    {
        if (AppBuildInfo.IsStoreBuild)
            return Task.FromResult((false, "MSI-Mode отключён в Microsoft Store Edition."));

        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(device.RegistrySubKey)
                || !device.RegistrySubKey.StartsWith(PciEnumRoot + "\\", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Некорректный путь PCI-устройства.");
            }

            try
            {
                _registry.WriteValue(
                    RegistryHiveKind.LocalMachine,
                    RegistryBitness.Registry64,
                    device.RegistrySubKey,
                    "MSISupported",
                    RegistryDataType.DWord,
                    enable ? 1 : 0);

                return (true, enable
                    ? $"MSI-Mode включён для «{device.DeviceName}». Требуется перезагрузка ПК."
                    : $"MSI-Mode отключён для «{device.DeviceName}». Требуется перезагрузка ПК.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }, ct);
    }

    private static string? MapCategory(string deviceClass) => deviceClass.ToUpperInvariant() switch
    {
        "DISPLAY" => "GPU",
        "NET" => "NIC",
        "MEDIA" or "AUDIOENDPOINT" => "Audio",
        "SCSIADAPTER" or "HDC" => "Storage",
        _ => null
    };
}
