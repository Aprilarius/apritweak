using System.Diagnostics;
using System.Globalization;
using System.ServiceProcess;
using System.Text;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;

namespace ApriTweaker.Engine.Operations;

public static class ServiceScHelper
{
    public static string ToScModeArg(ServiceStartModeValue startMode) => startMode switch
    {
        ServiceStartModeValue.Automatic => "auto",
        ServiceStartModeValue.Manual => "demand",
        ServiceStartModeValue.Disabled => "disabled",
        _ => throw new ArgumentOutOfRangeException(nameof(startMode), startMode, null)
    };

    public static string ValidateServiceName(string serviceName) =>
        SecurityGuard.ValidateServiceName(serviceName);
}

public sealed class ServiceAccessor : IServiceAccessor
{
    private readonly IRegistryAccessor _registry;

    public ServiceAccessor(IRegistryAccessor registry)
    {
        _registry = registry;
    }

    public bool Exists(string serviceName)
    {
        var safeName = ServiceScHelper.ValidateServiceName(serviceName);
        var read = _registry.ReadValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            $"SYSTEM\\CurrentControlSet\\Services\\{safeName}",
            "Start");
        return read.Exists;
    }

    public ServiceStartModeValue? GetStartMode(string serviceName)
    {
        var safeName = ServiceScHelper.ValidateServiceName(serviceName);
        var read = _registry.ReadValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            $"SYSTEM\\CurrentControlSet\\Services\\{safeName}",
            "Start");

        if (!read.Exists || read.Value is null)
        {
            return null;
        }

        if (!RegistryValueParser.TryParseInt32(read.Value, out var code))
        {
            return null;
        }

        return code switch
        {
            2 => ServiceStartModeValue.Automatic,
            3 => ServiceStartModeValue.Manual,
            4 => ServiceStartModeValue.Disabled,
            _ => null
        };
    }

    public void SetStartMode(string serviceName, ServiceStartModeValue startMode)
    {
        SetStartModeAsync(serviceName, startMode, CancellationToken.None).GetAwaiter().GetResult();
    }

    public async Task SetStartModeAsync(string serviceName, ServiceStartModeValue startMode, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var safeName = ServiceScHelper.ValidateServiceName(serviceName);
        var modeArg = ServiceScHelper.ToScModeArg(startMode);

        var oem = ProcessCommandRunner.GetOemEncoding();
        var psi = new ProcessStartInfo
        {
            FileName = SystemExecutablePaths.System32("sc.exe"),
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = oem,
            StandardErrorEncoding = oem
        };
        psi.ArgumentList.Add("config");
        psi.ArgumentList.Add(safeName);
        psi.ArgumentList.Add("start=");
        psi.ArgumentList.Add(modeArg);

        var output = new StringBuilder();
        var error = new StringBuilder();
        var outEof = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var errEof = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scProcess = new Process { StartInfo = psi };
        scProcess.OutputDataReceived += (_, e) => { if (e.Data is null) { outEof.TrySetResult(); return; } lock (output) output.AppendLine(e.Data); };
        scProcess.ErrorDataReceived += (_, e) => { if (e.Data is null) { errEof.TrySetResult(); return; } lock (error) error.AppendLine(e.Data); };
        if (!scProcess.Start())
        {
            throw new InvalidOperationException($"Failed to launch sc.exe for service '{safeName}'.");
        }
        scProcess.BeginOutputReadLine();
        scProcess.BeginErrorReadLine();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            await scProcess.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            try
            {
                await Task.WhenAll(outEof.Task, errEof.Task).WaitAsync(TimeSpan.FromSeconds(2), timeoutCts.Token).ConfigureAwait(false);
            }
            catch (System.TimeoutException)
            {
                // Best-effort drain.
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            try { scProcess.Kill(entireProcessTree: true); scProcess.WaitForExit(1000); } catch { }
            throw new System.TimeoutException($"sc config timed out for '{safeName}'.");
        }
        catch (OperationCanceledException)
        {
            try { scProcess.Kill(entireProcessTree: true); scProcess.WaitForExit(1000); } catch { }
            throw;
        }

        if (scProcess.ExitCode != 0)
        {
            string outText, errText;
            lock (output) outText = output.ToString().Trim();
            lock (error) errText = error.ToString().Trim();
            throw new InvalidOperationException(
                $"sc config failed for '{safeName}' (exit {scProcess.ExitCode}): {outText} {errText}".Trim());
        }

        await ApplyRuntimeStateAsync(safeName, startMode, ct).ConfigureAwait(false);
    }

    private static async Task ApplyRuntimeStateAsync(string safeName, ServiceStartModeValue startMode, CancellationToken ct)
    {
        try
        {
            using var controller = new ServiceController(safeName);
            ServiceControllerStatus? targetStatus = null;

            if (startMode == ServiceStartModeValue.Disabled &&
                controller.Status is ServiceControllerStatus.Running or ServiceControllerStatus.StartPending)
            {
                controller.Stop();
                targetStatus = ServiceControllerStatus.Stopped;
            }
            else if (startMode == ServiceStartModeValue.Automatic &&
                     controller.Status is ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending)
            {
                controller.Start();
                targetStatus = ServiceControllerStatus.Running;
            }

            if (targetStatus is null)
            {
                return;
            }

            var deadline = Environment.TickCount64 + 8000;
            while (Environment.TickCount64 < deadline)
            {
                ct.ThrowIfCancellationRequested();
                controller.Refresh();
                if (controller.Status == targetStatus.Value)
                {
                    break;
                }
                await Task.Delay(150, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Protected or demand-only services apply their start mode safely on the next reboot.
        }
    }
}

public sealed class ProcessCommandRunner : ICommandRunner
{
    static ProcessCommandRunner()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static Encoding GetOemEncoding()
    {
        try
        {
            return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        }
        catch
        {
            return Encoding.UTF8;
        }
    }

    public Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
        string command,
        bool usePowerShell = true,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        if (usePowerShell)
        {
            var utf8Cmd = "[Console]::InputEncoding = [Text.Encoding]::UTF8; [Console]::OutputEncoding = [Text.Encoding]::UTF8; $OutputEncoding = [Text.Encoding]::UTF8\n" + command;
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(utf8Cmd));
            return RunCoreAsync(
                SystemExecutablePaths.WindowsPowerShell(),
                ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand", encoded],
                rawArguments: null,
                Encoding.UTF8,
                onOutput,
                ct);
        }

        return RunCoreAsync(
            SystemExecutablePaths.System32("cmd.exe"),
            argsList: null,
            rawArguments: $"/d /c {command}",
            GetOemEncoding(),
            onOutput,
            ct);
    }

    public Task<(int ExitCode, string StdOut, string StdErr)> RunExecutableAsync(
        string executable,
        IEnumerable<string> arguments,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        var resolved = SystemExecutablePaths.ResolveTrustedExecutable(executable);
        var encoding = executable.Equals("winget", StringComparison.OrdinalIgnoreCase)
            || executable.Equals("winget.exe", StringComparison.OrdinalIgnoreCase)
            ? Encoding.UTF8
            : GetOemEncoding();

        return RunCoreAsync(resolved, arguments, rawArguments: null, encoding, onOutput, ct);
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunCoreAsync(
        string fileName,
        IEnumerable<string>? argsList,
        string? rawArguments,
        Encoding outputEncoding,
        Action<CommandOutputLine>? onOutput,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = outputEncoding,
            StandardErrorEncoding = outputEncoding
        };

        if (argsList is not null)
        {
            foreach (var arg in argsList)
            {
                psi.ArgumentList.Add(arg);
            }
        }
        else if (!string.IsNullOrEmpty(rawArguments))
        {
            psi.Arguments = rawArguments;
        }

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var stdOut = new StringBuilder();
        var stdErr = new StringBuilder();
        var stdOutEof = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stdErrEof = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) { stdOutEof.TrySetResult(); return; }
            lock (stdOut) stdOut.AppendLine(e.Data);
            try { onOutput?.Invoke(new CommandOutputLine(e.Data, IsError: false)); } catch { }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) { stdErrEof.TrySetResult(); return; }
            lock (stdErr) stdErr.AppendLine(e.Data);
            try { onOutput?.Invoke(new CommandOutputLine(e.Data, IsError: true)); } catch { }
        };

        ct.ThrowIfCancellationRequested();
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            try
            {
                await Task.WhenAll(stdOutEof.Task, stdErrEof.Task).WaitAsync(TimeSpan.FromSeconds(2), ct).ConfigureAwait(false);
            }
            catch (System.TimeoutException)
            {
                // Best-effort drain if a child process inherited stdout/stderr handles.
            }
        }
        catch (OperationCanceledException)
        {
            try { process.CancelOutputRead(); } catch { }
            try { process.CancelErrorRead(); } catch { }
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(1500);
                }
            }
            catch
            {
                // Process already exited.
            }
            throw;
        }

        string outText;
        string errText;
        lock (stdOut) outText = stdOut.ToString().Trim();
        lock (stdErr) errText = stdErr.ToString().Trim();
        return (process.ExitCode, outText, errText);
    }
}

public sealed class ScheduledTaskAccessor : IScheduledTaskAccessor
{
    private readonly ICommandRunner _runner;

    public ScheduledTaskAccessor(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<bool?> IsTaskEnabledAsync(string taskPath, string taskName, CancellationToken ct = default)
    {
        var escapedPath = PowerShellHelper.EscapeSingleQuoted(taskPath);
        var escapedName = PowerShellHelper.EscapeSingleQuoted(taskName);
        var cmd = $"$t = Get-ScheduledTask -TaskPath '{escapedPath}' -TaskName '{escapedName}' -ErrorAction SilentlyContinue; if ($null -eq $t) {{ 'MISSING' }} elseif ($t.Settings.Enabled) {{ 'ENABLED' }} else {{ 'DISABLED' }}";
        var (exitCode, stdout, _) = await _runner.RunAsync(cmd, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (exitCode != 0) return null;

        return stdout.Trim() switch
        {
            "ENABLED" => true,
            "DISABLED" => false,
            _ => null
        };
    }

    public async Task SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
    {
        var escapedPath = PowerShellHelper.EscapeSingleQuoted(taskPath);
        var escapedName = PowerShellHelper.EscapeSingleQuoted(taskName);
        var verb = enabled ? "Enable-ScheduledTask" : "Disable-ScheduledTask";
        var cmd = $"{verb} -TaskPath '{escapedPath}' -TaskName '{escapedName}' -ErrorAction Stop | Out-Null";
        var (exitCode, _, stderr) = await _runner.RunAsync(cmd, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"ScheduledTask operation failed for '{taskPath}{taskName}': {stderr}");
        }
    }
}
