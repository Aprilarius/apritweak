using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.System.Services;
using Windows.Win32.System.Threading;

namespace ApriTweaker.Engine.Services;

public static class TrustedInstallerGuard
{
    public static bool IsBlockedCommand(string? command) =>
        SecurityGuard.ContainsBlockedSecurityToken(command);

    public static bool IsTamperDisableTarget(TweakDefinition tweak) =>
        IsProtectedTarget(tweak);

    public static bool IsProtectedTarget(TweakDefinition tweak)
    {
        foreach (var op in tweak.Operations)
        {
            switch (op)
            {
                case RegistryOperation reg when SecurityGuard.ContainsBlockedSecurityToken(reg.SubKey)
                                                || SecurityGuard.ContainsBlockedSecurityToken(reg.ValueName):
                    return true;
                case ServiceOperation svc when SecurityGuard.IsBlockedServiceName(svc.ServiceName):
                    return true;
                case ScheduledTaskOperation task when SecurityGuard.ContainsBlockedSecurityToken(task.TaskPath)
                                                     || SecurityGuard.ContainsBlockedSecurityToken(task.TaskName):
                    return true;
                case CommandOperation cmd when SecurityGuard.ContainsBlockedSecurityToken(cmd.ApplyCommand)
                                               || SecurityGuard.ContainsBlockedSecurityToken(cmd.RevertCommand)
                                               || SecurityGuard.ContainsBlockedSecurityToken(cmd.DetectCommand):
                    return true;
            }
        }
        return false;
    }

    public static bool TargetsCurrentUserHive(TweakDefinition tweak) =>
        tweak.Operations.OfType<RegistryOperation>().Any(r => r.Hive == RegistryHiveKind.CurrentUser);

    public static string BuildPowerShellScript(TweakDefinition tweak) =>
        PowerShellHelper.BuildScriptForTweak(tweak, isRollback: false, stopOnError: true);
}

public sealed class WindowsTrustedInstallerRunner : ITrustedInstallerRunner
{
    public bool IsAvailable => !AppBuildInfo.IsStoreBuild && ElevationHelper.IsElevated();

    public Task<(int ExitCode, string StdOut, string StdErr)> RunCommandAsync(
        string command,
        bool usePowerShell = true,
        CancellationToken ct = default)
    {
        if (AppBuildInfo.IsStoreBuild)
        {
            return Task.FromResult((-1, string.Empty, "Операции TrustedInstaller отключены в Microsoft Store Edition."));
        }

        if (!ElevationHelper.IsElevated())
        {
            return Task.FromResult((-1, string.Empty, "Требуются права администратора (Administrator) для запуска операций TrustedInstaller."));
        }

        if (TrustedInstallerGuard.IsBlockedCommand(command))
        {
            return Task.FromResult((-1, string.Empty, "Операция заблокирована: изменение компонентов Windows Defender / Tamper Protection запрещено."));
        }

        return Task.Run(() => ExecuteWithTrustedInstallerToken(command, usePowerShell, ct), ct);
    }

    private static readonly SemaphoreSlim _privilegeGate = new(1, 1);

    private static unsafe (int ExitCode, string StdOut, string StdErr) ExecuteWithTrustedInstallerToken(
        string command,
        bool usePowerShell,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var workDir = CreateRestrictedTempDirectory();
        var outPath = Path.Combine(workDir, "stdout.txt");
        var errPath = Path.Combine(workDir, "stderr.txt");

        HANDLE hTiProcess = default;
        HANDLE hTiToken = default;
        HANDLE hDupToken = default;
        PROCESS_INFORMATION procInfo = default;

        try
        {
            _privilegeGate.Wait(ct);
            var privilegeEnabled = false;
            try
            {
                if (!SetPrivilege("SeDebugPrivilege", enable: true))
                {
                    return (-1, string.Empty, "Не удалось активировать SeDebugPrivilege.");
                }
                privilegeEnabled = true;

                var tiPid = EnsureTrustedInstallerRunning(ct);
                if (tiPid <= 0)
                {
                    return (-1, string.Empty, "Не удалось запустить или найти системную службу TrustedInstaller.");
                }

                hTiProcess = PInvoke.OpenProcess(
                    PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION,
                    false,
                    (uint)tiPid);
                if (hTiProcess.IsNull)
                {
                    var err = Marshal.GetLastWin32Error();
                    return (-1, string.Empty, $"Не удалось открыть процесс службы TrustedInstaller (Win32 {err}).");
                }

                if (!PInvoke.OpenProcessToken(
                        hTiProcess,
                        TOKEN_ACCESS_MASK.TOKEN_DUPLICATE | TOKEN_ACCESS_MASK.TOKEN_QUERY | TOKEN_ACCESS_MASK.TOKEN_ASSIGN_PRIMARY,
                        &hTiToken))
                {
                    var err = Marshal.GetLastWin32Error();
                    return (-1, string.Empty, $"Не удалось получить токен процесса TrustedInstaller (Win32 {err}).");
                }

                if (!PInvoke.DuplicateTokenEx(
                        hTiToken,
                        TOKEN_ACCESS_MASK.TOKEN_ALL_ACCESS,
                        null,
                        SECURITY_IMPERSONATION_LEVEL.SecurityImpersonation,
                        TOKEN_TYPE.TokenPrimary,
                        &hDupToken))
                {
                    var err = Marshal.GetLastWin32Error();
                    return (-1, string.Empty, $"Не удалось дублировать токен TrustedInstaller (Win32 {err}).");
                }
            }
            finally
            {
                if (privilegeEnabled)
                {
                    SetPrivilege("SeDebugPrivilege", enable: false);
                }
                _privilegeGate.Release();
            }

            string scriptToRun;
            if (usePowerShell)
            {
                scriptToRun = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; $OutputEncoding = [Text.Encoding]::UTF8\n" + command;
            }
            else
            {
                var safeCmdExe = PowerShellHelper.EscapeSingleQuoted(SystemExecutablePaths.System32("cmd.exe"));
                var cmdB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(command));
                scriptToRun = $"$__cmd = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{cmdB64}'))\n"
                            + $"$__psi = New-Object System.Diagnostics.ProcessStartInfo '{safeCmdExe}', ('/d /c ' + $__cmd)\n"
                            + "$__psi.UseShellExecute = $false\n"
                            + "$__proc = [Diagnostics.Process]::Start($__psi)\n"
                            + "try { $__proc.WaitForExit(); $global:LASTEXITCODE = $__proc.ExitCode } finally { if ($null -ne $__proc) { $__proc.Dispose() } }";
            }

            var safeOut = PowerShellHelper.EscapeSingleQuoted(outPath);
            var safeErr = PowerShellHelper.EscapeSingleQuoted(errPath);
            var wrappedScript = $"$PSDefaultParameterValues['Out-File:Encoding'] = 'utf8'\n$global:LASTEXITCODE = 0\n$__tiExit = 0\ntry {{\n    & {{\n{scriptToRun}\n    }} 1>'{safeOut}' 2>'{safeErr}'\n    if ($LASTEXITCODE -ne 0) {{ $__tiExit = $LASTEXITCODE }}\n}} catch {{\n    ($_ | Out-String) | Out-File -FilePath '{safeErr}' -Encoding UTF8 -Append\n    $__tiExit = if ($LASTEXITCODE -ne 0) {{ $LASTEXITCODE }} else {{ 1 }}\n}}\nexit $__tiExit";
            var encodedCmd = Convert.ToBase64String(Encoding.Unicode.GetBytes(wrappedScript));

            var psExe = SystemExecutablePaths.WindowsPowerShell();
            var cmdLine = $"\"{psExe}\" -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encodedCmd}";

            var startupInfo = new STARTUPINFOW
            {
                cb = (uint)sizeof(STARTUPINFOW),
                dwFlags = STARTUPINFOW_FLAGS.STARTF_USESHOWWINDOW,
                wShowWindow = 0
            };

            var cmdChars = (cmdLine + '\0').ToCharArray();
            using var safeDupToken = new Microsoft.Win32.SafeHandles.SafeAccessTokenHandle((nint)hDupToken.Value);
            hDupToken = default;
            fixed (char* pCmd = cmdChars)
            {
                var cmdSpan = new Span<char>(pCmd, cmdChars.Length);
                var ok = PInvoke.CreateProcessWithToken(
                    safeDupToken,
                    CREATE_PROCESS_LOGON_FLAGS.LOGON_WITH_PROFILE,
                    null,
                    ref cmdSpan,
                    PROCESS_CREATION_FLAGS.CREATE_NO_WINDOW | PROCESS_CREATION_FLAGS.CREATE_UNICODE_ENVIRONMENT,
                    null,
                    null,
                    in startupInfo,
                    out procInfo);

                if (!ok)
                {
                    var lastErr = Marshal.GetLastWin32Error();
                    return (-1, string.Empty, $"CreateProcessWithTokenW завершился с ошибкой Win32 ({lastErr}).");
                }
            }

            var deadline = Environment.TickCount64 + (long)TimeSpan.FromMinutes(10).TotalMilliseconds;
            while (true)
            {
                if (ct.IsCancellationRequested)
                {
                    KillProcessTreeSafe(procInfo.dwProcessId, procInfo.hProcess);
                    ct.ThrowIfCancellationRequested();
                }

                if (Environment.TickCount64 >= deadline)
                {
                    KillProcessTreeSafe(procInfo.dwProcessId, procInfo.hProcess);
                    return (-1, string.Empty, "Операция TrustedInstaller превысила лимит ожидания (10 минут).");
                }

                var wait = PInvoke.WaitForSingleObject(procInfo.hProcess, 250);
                if (wait == WAIT_EVENT.WAIT_OBJECT_0)
                {
                    break;
                }
                if (wait == WAIT_EVENT.WAIT_FAILED)
                {
                    var err = Marshal.GetLastWin32Error();
                    return (-1, string.Empty, $"WaitForSingleObject завершился с ошибкой Win32 ({err}).");
                }
            }

            uint exitCode = 0;
            if (!PInvoke.GetExitCodeProcess(procInfo.hProcess, &exitCode))
            {
                var err = Marshal.GetLastWin32Error();
                return (-1, string.Empty, $"GetExitCodeProcess завершился с ошибкой Win32 ({err}).");
            }

            var stdout = File.Exists(outPath) ? File.ReadAllText(outPath, Encoding.UTF8).Trim() : string.Empty;
            var stderr = File.Exists(errPath) ? File.ReadAllText(errPath, Encoding.UTF8).Trim() : string.Empty;
            return (unchecked((int)exitCode), stdout, stderr);
        }
        finally
        {
            if (!procInfo.hThread.IsNull) PInvoke.CloseHandle(procInfo.hThread);
            if (!procInfo.hProcess.IsNull) PInvoke.CloseHandle(procInfo.hProcess);
            if (!hDupToken.IsNull) PInvoke.CloseHandle(hDupToken);
            if (!hTiToken.IsNull) PInvoke.CloseHandle(hTiToken);
            if (!hTiProcess.IsNull) PInvoke.CloseHandle(hTiProcess);

            try
            {
                if (Directory.Exists(workDir)) Directory.Delete(workDir, recursive: true);
            }
            catch
            {
                // Ignore temp cleanup failure
            }
        }
    }

    private static string CreateRestrictedTempDirectory()
    {
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var baseTemp = string.IsNullOrWhiteSpace(winDir)
            ? AppDataPaths.GetRootDirectory()
            : Path.Combine(winDir, "Temp");
        var workDir = Path.Combine(baseTemp, $"ApriTI_{Guid.NewGuid():N}");

        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        var inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"),
            FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));

        FileSystemAclExtensions.CreateDirectory(security, workDir);
        return workDir;
    }

    private static unsafe void KillProcessTreeSafe(uint processId, HANDLE hProcess)
    {
        if (processId > 0)
        {
            try
            {
                using var process = Process.GetProcessById(unchecked((int)processId));
                process.Kill(entireProcessTree: true);
                process.WaitForExit(1500);
                return;
            }
            catch
            {
                // Fall back to direct handle termination below.
            }
        }

        if (PInvoke.TerminateProcess(hProcess, 1))
        {
            PInvoke.WaitForSingleObject(hProcess, 1500);
        }
    }

    private static unsafe int EnsureTrustedInstallerRunning(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            using var sc = new ServiceController("TrustedInstaller");
            if (sc.Status != ServiceControllerStatus.Running)
            {
                var deadline = Environment.TickCount64 + 10000;
                if (sc.Status == ServiceControllerStatus.StopPending)
                {
                    while (Environment.TickCount64 < deadline)
                    {
                        ct.ThrowIfCancellationRequested();
                        sc.Refresh();
                        if (sc.Status == ServiceControllerStatus.Stopped) break;
                        ct.WaitHandle.WaitOne(150);
                    }
                }

                if (sc.Status == ServiceControllerStatus.Stopped)
                {
                    sc.Start();
                }

                while (Environment.TickCount64 < deadline)
                {
                    ct.ThrowIfCancellationRequested();
                    sc.Refresh();
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        break;
                    }
                    ct.WaitHandle.WaitOne(150);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return -1;
        }

        using var hScm = PInvoke.OpenSCManager(null, null, 0x0001u); // SC_MANAGER_CONNECT
        if (hScm.IsInvalid)
        {
            return -1;
        }

        using var hService = PInvoke.OpenService(hScm, "TrustedInstaller", 0x0004u); // SERVICE_QUERY_STATUS
        if (hService.IsInvalid)
        {
            return -1;
        }

        Span<byte> buffer = stackalloc byte[sizeof(SERVICE_STATUS_PROCESS)];
        for (var i = 0; i < 10; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (PInvoke.QueryServiceStatusEx(hService, SC_STATUS_TYPE.SC_STATUS_PROCESS_INFO, buffer, out _))
            {
                var status = MemoryMarshal.Read<SERVICE_STATUS_PROCESS>(buffer);
                if (status.dwProcessId > 0)
                {
                    return unchecked((int)status.dwProcessId);
                }
            }
            ct.WaitHandle.WaitOne(150);
        }

        return -1;
    }

    private static unsafe bool SetPrivilege(string privilegeName, bool enable)
    {
        HANDLE hToken = default;
        try
        {
            if (!PInvoke.OpenProcessToken(
                    PInvoke.GetCurrentProcess(),
                    TOKEN_ACCESS_MASK.TOKEN_ADJUST_PRIVILEGES | TOKEN_ACCESS_MASK.TOKEN_QUERY,
                    &hToken))
            {
                return false;
            }

            if (!PInvoke.LookupPrivilegeValue(null, privilegeName, out var luid))
            {
                return false;
            }

            var tp = new TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1
            };
            tp.Privileges[0] = new LUID_AND_ATTRIBUTES
            {
                Luid = luid,
                Attributes = enable ? TOKEN_PRIVILEGES_ATTRIBUTES.SE_PRIVILEGE_ENABLED : default
            };

            if (!PInvoke.AdjustTokenPrivileges(hToken, false, &tp, 0, null, null))
            {
                return false;
            }

            // AdjustTokenPrivileges returns TRUE even when ERROR_NOT_ALL_ASSIGNED (1300) occurs.
            return Marshal.GetLastWin32Error() == 0;
        }
        finally
        {
            if (!hToken.IsNull) PInvoke.CloseHandle(hToken);
        }
    }
}
