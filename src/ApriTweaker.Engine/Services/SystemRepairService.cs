using System.Globalization;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Inspects and safely removes common Windows policy locks (TaskMgr, Regedit, CMD, Control Panel, Run)
/// often left behind by malware or third-party scripts, plus Icon/Thumbnail cache rebuild.
/// </summary>
public sealed class SystemRepairService : ISystemRepairService
{
    private sealed record LockSpec(
        string Id,
        string TitleRu,
        string TitleEn,
        RegistryHiveKind Hive,
        string SubKey,
        string ValueName);

    private static readonly LockSpec[] Specs =
    [
        new("taskmgr-hkcu", "Диспетчер задач (Task Manager · HKCU)", "Task Manager (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr"),
        new("taskmgr-hklm", "Диспетчер задач (Task Manager · HKLM)", "Task Manager (HKLM)", RegistryHiveKind.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr"),
        new("regedit-hkcu", "Редактор реестра (Regedit · HKCU)", "Registry Editor (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableRegistryTools"),
        new("cmd-hkcu", "Командная строка (CMD · HKCU)", "Command Prompt (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Policies\Microsoft\Windows\System", "DisableCMD"),
        new("controlpanel-hkcu", "Панель управления и Параметры (HKCU)", "Control Panel & Settings (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoControlPanel"),
        new("folderoptions-hkcu", "Параметры папок Проводника (HKCU)", "Explorer Folder Options (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoFolderOptions"),
        new("run-hkcu", "Диалог «Выполнить» Win+R (HKCU)", "Run Dialog Win+R (HKCU)", RegistryHiveKind.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRun")
    ];

    private readonly IRegistryAccessor _registry;
    private readonly ICommandRunner _runner;

    public SystemRepairService(IRegistryAccessor registry, ICommandRunner runner)
    {
        _registry = registry;
        _runner = runner;
    }

    public IReadOnlyList<RegistryLockItem> InspectPolicyLocks()
    {
        var list = new List<RegistryLockItem>(Specs.Length);
        foreach (var spec in Specs)
        {
            var isLocked = IsLockActive(spec);
            list.Add(new RegistryLockItem(spec.Id, spec.TitleRu, spec.TitleEn, spec.Hive, spec.SubKey, spec.ValueName, isLocked));
        }
        return list;
    }

    public (int UnlockedCount, string Summary) UnlockAllPolicyLocks()
    {
        var unlocked = 0;
        foreach (var spec in Specs)
        {
            if (!IsLockActive(spec)) continue;
            try
            {
                _registry.DeleteValue(spec.Hive, RegistryBitness.Registry64, spec.SubKey, spec.ValueName);
                unlocked++;
            }
            catch
            {
                // Skip HKLM locks when running without elevation
            }
        }

        var msg = unlocked == 0
            ? "Блокировок системных инструментов не обнаружено."
            : $"Снято блокировок: {unlocked}.";
        return (unlocked, msg);
    }

    public (bool Success, string Message) UnlockPolicyLock(string lockId)
    {
        var spec = Specs.FirstOrDefault(s => string.Equals(s.Id, lockId, StringComparison.OrdinalIgnoreCase));
        if (spec is null)
        {
            return (false, $"Неизвестный идентификатор блокировки: {lockId}");
        }

        try
        {
            _registry.DeleteValue(spec.Hive, RegistryBitness.Registry64, spec.SubKey, spec.ValueName);
            return (true, $"Разблокировано: {spec.TitleRu}");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string Message)> RebuildIconAndThumbnailCacheAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        const string script = """
            $cacheDir = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Explorer'
            Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
            Start-Sleep -Milliseconds 700
            Get-ChildItem -Path $cacheDir -Filter 'iconcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
            Get-ChildItem -Path $cacheDir -Filter 'thumbcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
            Start-Process explorer.exe
            Write-Output 'Icon and thumbnail caches rebuilt.'
            """;

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, "Кэш иконок и миниатюр Проводника пересобран.")
            : (false, !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout);
    }

    private bool IsLockActive(LockSpec spec)
    {
        try
        {
            var res = _registry.ReadValue(spec.Hive, RegistryBitness.Registry64, spec.SubKey, spec.ValueName);
            if (!res.Exists || res.Value is null) return false;
            return int.TryParse(Convert.ToString(res.Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var val) && val > 0;
        }
        catch
        {
            return false;
        }
    }
}
