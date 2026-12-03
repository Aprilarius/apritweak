using System.Collections.Concurrent;
using System.Globalization;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

public sealed class TweakEngine : ITweakEngine, IDisposable
{
    private readonly IRegistryAccessor _registry;
    private readonly IServiceAccessor _services;
    private readonly IScheduledTaskAccessor _tasks;
    private readonly ICommandRunner _commands;
    private readonly IBackupStore _backups;
    private readonly IAuditLogger _audit;
    private readonly IDesiredStateStore? _desiredState;
    private readonly ITrustedInstallerRunner? _trustedInstaller;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _tweakLocks = new(StringComparer.OrdinalIgnoreCase);

    public int CurrentOsBuild { get; }

    public TweakEngine(
        IRegistryAccessor registry,
        IServiceAccessor services,
        IScheduledTaskAccessor tasks,
        ICommandRunner commands,
        IBackupStore backups,
        IAuditLogger audit,
        int? osBuildOverride = null,
        IDesiredStateStore? desiredState = null,
        ITrustedInstallerRunner? trustedInstaller = null)
    {
        _registry = registry;
        _services = services;
        _tasks = tasks;
        _commands = commands;
        _backups = backups;
        _audit = audit;
        _desiredState = desiredState;
        _trustedInstaller = trustedInstaller;
        CurrentOsBuild = osBuildOverride ?? Environment.OSVersion.Version.Build;
    }

    private SemaphoreSlim GetLock(string tweakId) =>
        _tweakLocks.GetOrAdd(tweakId, static _ => new SemaphoreSlim(1, 1));

    private bool IsSupportedBuild(TweakDefinition tweak) =>
        CurrentOsBuild >= tweak.MinWindowsBuild
        && (!tweak.MaxWindowsBuild.HasValue || CurrentOsBuild <= tweak.MaxWindowsBuild.Value);

    public async Task<TweakStatusSnapshot> DetectStateAsync(TweakDefinition tweak, CancellationToken ct = default)
    {
        var gate = GetLock(tweak.Id);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<TweakStatusSnapshot> DetectStateCoreAsync(TweakDefinition tweak, CancellationToken ct)
    {
        if (!IsSupportedBuild(tweak))
        {
            return new TweakStatusSnapshot(tweak.Id, TweakState.Unsupported);
        }

        try
        {
            var states = new List<TweakState>(tweak.Operations.Count);
            foreach (var op in tweak.Operations)
            {
                ct.ThrowIfCancellationRequested();
                states.Add(await DetectOperationStateAsync(op, ct).ConfigureAwait(false));
            }

            if (states.Count == 0) return new TweakStatusSnapshot(tweak.Id, TweakState.Unknown);
            if (states.All(s => s == TweakState.Unsupported)) return new TweakStatusSnapshot(tweak.Id, TweakState.Unsupported);
            if (states.All(s => s == TweakState.Unknown)) return new TweakStatusSnapshot(tweak.Id, TweakState.Unknown);
            if (states.Any(s => s == TweakState.Error)) return new TweakStatusSnapshot(tweak.Id, TweakState.Error);
            if (states.All(s => s is TweakState.Applied or TweakState.Unknown or TweakState.Unsupported) && states.Any(s => s == TweakState.Applied))
                return new TweakStatusSnapshot(tweak.Id, TweakState.Applied);
            if (states.All(s => s is TweakState.Default or TweakState.Unknown or TweakState.Unsupported) && states.Any(s => s == TweakState.Default))
                return new TweakStatusSnapshot(tweak.Id, TweakState.Default);

            return new TweakStatusSnapshot(tweak.Id, TweakState.Custom);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new TweakStatusSnapshot(tweak.Id, TweakState.Error, ex.Message);
        }
    }

    public async Task<IReadOnlyDictionary<string, TweakStatusSnapshot>> DetectAllAsync(
        IEnumerable<TweakDefinition> tweaks,
        CancellationToken ct = default)
    {
        var results = new ConcurrentDictionary<string, TweakStatusSnapshot>(StringComparer.OrdinalIgnoreCase);
        using var processThrottle = new SemaphoreSlim(Math.Min(4, Environment.ProcessorCount));

        var tasks = tweaks.Select(async tweak =>
        {
            var hasProcessOp = tweak.Operations.Any(static op => op is ScheduledTaskOperation or CommandOperation);
            if (hasProcessOp)
            {
                await processThrottle.WaitAsync(ct).ConfigureAwait(false);
            }

            try
            {
                results[tweak.Id] = await DetectStateAsync(tweak, ct).ConfigureAwait(false);
            }
            finally
            {
                if (hasProcessOp)
                {
                    processThrottle.Release();
                }
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return results;
    }

    public async Task<TweakExecutionResult> ApplyAsync(TweakDefinition tweak, CancellationToken ct = default)
    {
        if (tweak.Operations.Count == 0)
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Unsupported,
                "Твик не содержит исполняемых операций.");
        }

        if (TrustedInstallerGuard.IsTamperDisableTarget(tweak))
        {
            const string blocked = "Операция заблокирована: изменение компонентов Windows Defender / Tamper Protection запрещено.";
            await LogOutcomeAsync(tweak, AuditAction.Error, TweakState.Unknown, TweakState.Error, false, blocked, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Error, blocked);
        }

        var gate = GetLock(tweak.Id);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        var backupCreated = false;
        var previous = TweakState.Unknown;

        try
        {
            previous = (await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false)).State;
            if (previous == TweakState.Unsupported)
            {
                return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Unsupported,
                    $"Not supported on Windows build {CurrentOsBuild}.");
            }

            backupCreated = await EnsureBaselineBackupAsync(tweak, ct).ConfigureAwait(false);
            var preApplySnapshot = await CaptureBackupAsync(tweak, ct).ConfigureAwait(false);
            var executedOps = new List<TweakOperation>(tweak.Operations.Count);

            try
            {
                foreach (var op in tweak.Operations)
                {
                    ct.ThrowIfCancellationRequested();
                    await ApplyOperationAsync(op, ct).ConfigureAwait(false);
                    executedOps.Add(op);
                }
            }
            catch
            {
                var rollbackSucceeded = true;
                if (executedOps.Count > 0)
                {
                    rollbackSucceeded = await RollbackExecutedOperationsAsync(executedOps, preApplySnapshot).ConfigureAwait(false);
                }

                if (backupCreated && rollbackSucceeded)
                {
                    try
                    {
                        await _backups.RemoveBackupAsync(tweak.Id, CancellationToken.None).ConfigureAwait(false);
                        backupCreated = false;
                    }
                    catch
                    {
                        // Ignore cleanup error.
                    }
                }

                throw;
            }

            var verified = await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false);
            var success = verified.State is TweakState.Applied or TweakState.Unknown;
            var message = verified.State == TweakState.Applied
                ? "Применено и проверено."
                : verified.State == TweakState.Unknown
                ? "Команда выполнена."
                : $"Применение не подтверждено (текущий статус: {verified.State}).";

            if (success && _desiredState is not null)
            {
                await _desiredState.MarkAppliedAsync(tweak.Id, ct).ConfigureAwait(false);
            }

            await LogOutcomeAsync(tweak, AuditAction.Apply, previous, verified.State, success, message, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, success, previous, verified.State, message, backupCreated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await LogErrorSafeAsync(tweak, previous, ex.Message).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Error, ex.Message, backupCreated);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<TweakExecutionResult> ApplyAsTrustedInstallerAsync(TweakDefinition tweak, CancellationToken ct = default)
    {
        if (tweak.Operations.Count == 0)
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Unsupported,
                "Твик не содержит исполняемых операций.");
        }

        if (tweak.RiskLevel != TweakRiskLevel.Expert)
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Unknown,
                "TrustedInstaller execution is permitted only for Expert tweaks.");
        }

        if (TrustedInstallerGuard.IsProtectedTarget(tweak))
        {
            const string blockedMsg = "Операция заблокирована: изменение компонентов Windows Defender / Tamper Protection запрещено.";
            await LogOutcomeAsync(tweak, AuditAction.Error, TweakState.Unknown, TweakState.Error, false, blockedMsg, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Error, blockedMsg);
        }

        if (TrustedInstallerGuard.TargetsCurrentUserHive(tweak))
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Unknown,
                "Операции HKCU (текущего пользователя) не выполняются под токеном TrustedInstaller.");
        }

        if (_trustedInstaller is null || !_trustedInstaller.IsAvailable)
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Unknown,
                "Исполнитель TrustedInstaller недоступен (требуются права администратора).");
        }

        var gate = GetLock(tweak.Id);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        var backupCreated = false;
        var previous = TweakState.Unknown;

        try
        {
            previous = (await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false)).State;
            if (previous == TweakState.Unsupported)
            {
                return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Unsupported,
                    $"Not supported on Windows build {CurrentOsBuild}.");
            }

            backupCreated = await EnsureBaselineBackupAsync(tweak, ct).ConfigureAwait(false);

            var script = TrustedInstallerGuard.BuildPowerShellScript(tweak);
            var (exitCode, _, stderr) = await _trustedInstaller.RunCommandAsync(script, usePowerShell: true, ct).ConfigureAwait(false);
            if (exitCode != 0)
            {
                var failMsg = string.IsNullOrWhiteSpace(stderr)
                    ? $"TrustedInstaller команда завершилась с кодом {exitCode}."
                    : stderr;
                await LogOutcomeAsync(tweak, AuditAction.Error, previous, TweakState.Error, false, failMsg, ct).ConfigureAwait(false);
                return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Error, failMsg, backupCreated);
            }

            var verified = await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false);
            var success = verified.State is TweakState.Applied or TweakState.Unknown;
            var message = success
                ? "Применено через TrustedInstaller и проверено."
                : $"Применение через TrustedInstaller не подтверждено ({verified.State}).";

            if (success && _desiredState is not null)
            {
                await _desiredState.MarkAppliedAsync(tweak.Id, ct).ConfigureAwait(false);
            }

            await LogOutcomeAsync(tweak, AuditAction.Apply, previous, verified.State, success, $"[TrustedInstaller] {message}", ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, success, previous, verified.State, message, backupCreated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await LogErrorSafeAsync(tweak, previous, ex.Message).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Error, ex.Message, backupCreated);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<TweakExecutionResult> RevertAsync(TweakDefinition tweak, CancellationToken ct = default)
    {
        var gate = GetLock(tweak.Id);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        var previous = TweakState.Unknown;

        try
        {
            previous = (await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false)).State;
            var backup = await _backups.GetBackupAsync(tweak.Id, ct).ConfigureAwait(false);
            if (backup is null && previous == TweakState.Unsupported)
            {
                return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Unsupported,
                    $"Not supported on Windows build {CurrentOsBuild}.");
            }

            if (backup is not null && backup.Entries.Count > 0)
            {
                await RestoreFromBackupAsync(backup, ct).ConfigureAwait(false);
                await RevertCommandsOnlyAsync(tweak, ct).ConfigureAwait(false);
            }
            else
            {
                for (var i = tweak.Operations.Count - 1; i >= 0; i--)
                {
                    ct.ThrowIfCancellationRequested();
                    await RevertOperationToDefaultAsync(tweak.Operations[i], ct).ConfigureAwait(false);
                }
            }

            var verified = await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false);
            var hasCmdOps = tweak.Operations.OfType<CommandOperation>().Any();
            var success = verified.State != TweakState.Error
                && verified.State != TweakState.Applied
                && (backup is not null || verified.State == TweakState.Default || (hasCmdOps && verified.State == TweakState.Unknown));

            if (success)
            {
                if (backup is not null)
                {
                    await _backups.RemoveBackupAsync(tweak.Id, ct).ConfigureAwait(false);
                }
                if (_desiredState is not null)
                {
                    await _desiredState.UnmarkAsync(tweak.Id, ct).ConfigureAwait(false);
                }
            }

            var message = !success
                ? $"Откат не подтверждён (текущий статус: {verified.State})."
                : backup is not null
                    ? "Восстановлено из базового бэкапа."
                    : "Возвращено к стандартным настройкам Windows.";

            await LogOutcomeAsync(tweak, AuditAction.Revert, previous, verified.State, success, message, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, success, previous, verified.State, message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await LogErrorSafeAsync(tweak, previous, ex.Message).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Error, ex.Message);
        }
        finally
        {
            gate.Release();
        }
    }

    public Task<object?> ReadPrimaryValueAsync(TweakDefinition tweak, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var primary = tweak.Operations.OfType<RegistryOperation>().FirstOrDefault();
        if (primary is null) return Task.FromResult<object?>(null);

        var read = _registry.ReadValue(primary.Hive, primary.View, primary.SubKey, primary.ValueName);
        return Task.FromResult(read.Exists ? read.Value : null);
    }

    public async Task<TweakExecutionResult> ApplyWithValueAsync(TweakDefinition tweak, object customPrimaryValue, CancellationToken ct = default)
    {
        var firstRegIndex = -1;
        for (var i = 0; i < tweak.Operations.Count; i++)
        {
            if (tweak.Operations[i] is RegistryOperation)
            {
                firstRegIndex = i;
                break;
            }
        }

        if (firstRegIndex < 0)
        {
            return await ApplyAsync(tweak, ct).ConfigureAwait(false);
        }

        if (!tweak.HasChoices)
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Error,
                "Твик не поддерживает выбор пользовательского значения.");
        }

        var primaryRegOp = (RegistryOperation)tweak.Operations[firstRegIndex];
        if (!tweak.Choices.Any(c => ValuesEqual(primaryRegOp.ValueType, c.Value, customPrimaryValue)))
        {
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Error,
                $"Недопустимое значение параметра '{customPrimaryValue}'.");
        }

        if (TrustedInstallerGuard.IsTamperDisableTarget(tweak))
        {
            const string blocked = "Операция заблокирована: изменение компонентов Windows Defender / Tamper Protection запрещено.";
            await LogOutcomeAsync(tweak, AuditAction.Error, TweakState.Unknown, TweakState.Error, false, blocked, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, TweakState.Unknown, TweakState.Error, blocked);
        }

        var gate = GetLock(tweak.Id);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        var backupCreated = false;
        var previous = TweakState.Unknown;

        try
        {
            previous = (await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false)).State;
            if (previous == TweakState.Unsupported)
            {
                return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Unsupported,
                    $"Not supported on Windows build {CurrentOsBuild}.");
            }

            backupCreated = await EnsureBaselineBackupAsync(tweak, ct).ConfigureAwait(false);
            var preApplySnapshot = await CaptureBackupAsync(tweak, ct).ConfigureAwait(false);
            var executedOps = new List<TweakOperation>(tweak.Operations.Count);

            var targetReg = ((RegistryOperation)tweak.Operations[firstRegIndex]) with { AppliedValue = customPrimaryValue };
            try
            {
                for (var i = 0; i < tweak.Operations.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var opToRun = i == firstRegIndex ? targetReg : tweak.Operations[i];
                    await ApplyOperationAsync(opToRun, ct).ConfigureAwait(false);
                    executedOps.Add(opToRun);
                }
            }
            catch
            {
                var rollbackSucceeded = true;
                if (executedOps.Count > 0)
                {
                    rollbackSucceeded = await RollbackExecutedOperationsAsync(executedOps, preApplySnapshot).ConfigureAwait(false);
                }

                if (backupCreated && rollbackSucceeded)
                {
                    try
                    {
                        await _backups.RemoveBackupAsync(tweak.Id, CancellationToken.None).ConfigureAwait(false);
                        backupCreated = false;
                    }
                    catch
                    {
                        // Ignore cleanup error.
                    }
                }

                throw;
            }

            var read = _registry.ReadValue(targetReg.Hive, targetReg.View, targetReg.SubKey, targetReg.ValueName);
            var valueMatches = read.Exists && ValuesEqual(targetReg.ValueType, read.Value, customPrimaryValue);
            var verified = await DetectStateCoreAsync(tweak, ct).ConfigureAwait(false);
            var formattedValue = RegistryValueParser.FormatInvariant(customPrimaryValue);
            var message = valueMatches ? $"Параметр обновлён ({formattedValue})." : "Не удалось подтвердить значение параметра.";

            if (valueMatches && _desiredState is not null)
            {
                if (verified.State is TweakState.Applied or TweakState.Custom)
                {
                    await _desiredState.MarkAppliedAsync(tweak.Id, ct).ConfigureAwait(false);
                }
                else if (verified.State == TweakState.Default)
                {
                    await _desiredState.UnmarkAsync(tweak.Id, ct).ConfigureAwait(false);
                }
            }

            await LogOutcomeAsync(tweak, AuditAction.Apply, previous, verified.State, valueMatches, message, ct).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, valueMatches, previous, verified.State, message, backupCreated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await LogErrorSafeAsync(tweak, previous, ex.Message).ConfigureAwait(false);
            return new TweakExecutionResult(tweak.Id, false, previous, TweakState.Error, ex.Message, backupCreated);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<TweakExecutionResult>> ApplyBatchAsync(
        IEnumerable<TweakDefinition> tweaks,
        IProgress<(int Completed, int Total, string CurrentTitle)>? progress = null,
        CancellationToken ct = default)
    {
        var list = tweaks.ToList();
        var results = new List<TweakExecutionResult>(list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report((i, list.Count, list[i].Title));
            results.Add(await ApplyAsync(list[i], ct).ConfigureAwait(false));
        }
        progress?.Report((list.Count, list.Count, string.Empty));
        return results;
    }

    public async Task<IReadOnlyList<TweakExecutionResult>> RevertAllBackedUpAsync(
        IEnumerable<TweakDefinition> catalog,
        IProgress<(int Completed, int Total, string CurrentTitle)>? progress = null,
        CancellationToken ct = default)
    {
        var backups = await _backups.GetAllBackupsAsync(ct).ConfigureAwait(false);
        var byId = catalog
            .GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var results = new List<TweakExecutionResult>();

        for (var i = 0; i < backups.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var backup = backups[i];
            progress?.Report((i, backups.Count, backup.TweakTitle));

            results.Add(byId.TryGetValue(backup.TweakId, out var tweak)
                ? await RevertAsync(tweak, ct).ConfigureAwait(false)
                : await RevertOrphanBackupAsync(backup, ct).ConfigureAwait(false));
        }

        progress?.Report((backups.Count, backups.Count, string.Empty));
        return results;
    }

    public async Task<TweakExecutionResult> RevertOrphanBackupAsync(TweakBackupRecord backup, CancellationToken ct = default)
    {
        var gate = GetLock(backup.TweakId);
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await RestoreFromBackupAsync(backup, ct).ConfigureAwait(false);
            await _backups.RemoveBackupAsync(backup.TweakId, ct).ConfigureAwait(false);
            if (_desiredState is not null)
            {
                await _desiredState.UnmarkAsync(backup.TweakId, ct).ConfigureAwait(false);
            }

            const string msg = "Устаревший бэкап восстановлен и очищен.";
            await _audit.LogAsync(new AuditLogEntry
            {
                TweakId = backup.TweakId,
                TweakTitle = backup.TweakTitle,
                Action = AuditAction.Revert,
                PreviousState = TweakState.Applied,
                ResultState = TweakState.Default,
                Success = true,
                Message = msg
            }, ct).ConfigureAwait(false);

            return new TweakExecutionResult(backup.TweakId, true, TweakState.Applied, TweakState.Default, msg);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await _audit.LogAsync(new AuditLogEntry
            {
                TweakId = backup.TweakId,
                TweakTitle = backup.TweakTitle,
                Action = AuditAction.Error,
                PreviousState = TweakState.Unknown,
                ResultState = TweakState.Error,
                Success = false,
                Message = ex.Message
            }, ct).ConfigureAwait(false);
            return new TweakExecutionResult(backup.TweakId, false, TweakState.Unknown, TweakState.Error, ex.Message);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<bool> EnsureBaselineBackupAsync(TweakDefinition tweak, CancellationToken ct)
    {
        var existingBackup = await _backups.GetBackupAsync(tweak.Id, ct).ConfigureAwait(false);
        if (existingBackup is not null) return false;

        var baseline = await CaptureBackupAsync(tweak, ct).ConfigureAwait(false);
        await _backups.SaveBaselineIfMissingAsync(baseline, ct).ConfigureAwait(false);
        return true;
    }

    private async Task<TweakState> DetectOperationStateAsync(TweakOperation op, CancellationToken ct)
    {
        switch (op)
        {
            case RegistryOperation reg:
            {
                var read = _registry.ReadValue(reg.Hive, reg.View, reg.SubKey, reg.ValueName);
                if (read.Exists && ValuesEqual(reg.ValueType, read.Value, reg.AppliedValue))
                {
                    return TweakState.Applied;
                }

                if (reg.DefaultValue is null)
                {
                    return !read.Exists ? TweakState.Default : TweakState.Custom;
                }

                if (read.Exists && ValuesEqual(reg.ValueType, read.Value, reg.DefaultValue))
                {
                    return TweakState.Default;
                }

                return !read.Exists ? TweakState.Default : TweakState.Custom;
            }
            case ServiceOperation svc:
            {
                var mode = _services.GetStartMode(svc.ServiceName);
                if (mode is null) return TweakState.Unsupported;
                if (mode == svc.AppliedStartMode) return TweakState.Applied;
                if (mode == svc.DefaultStartMode) return TweakState.Default;
                return TweakState.Custom;
            }
            case ScheduledTaskOperation task:
            {
                var enabled = await _tasks.IsTaskEnabledAsync(task.TaskPath, task.TaskName, ct).ConfigureAwait(false);
                if (enabled is null) return TweakState.Unsupported;
                var expectedApplied = !task.DisableOnApply;
                return enabled.Value == expectedApplied ? TweakState.Applied : TweakState.Default;
            }
            case CommandOperation cmd:
            {
                if (!cmd.AllowAutoDetect || string.IsNullOrWhiteSpace(cmd.DetectCommand)) return TweakState.Unknown;
                var (code, stdout, _) = await _commands.RunAsync(cmd.DetectCommand, cmd.UsePowerShell, ct: ct).ConfigureAwait(false);
                if (code != 0) return TweakState.Custom;
                if (cmd.ExpectedAppliedOutput is not null)
                {
                    return stdout.Contains(cmd.ExpectedAppliedOutput, StringComparison.OrdinalIgnoreCase)
                        ? TweakState.Applied
                        : TweakState.Default;
                }
                return TweakState.Unknown;
            }
            default:
                return TweakState.Unknown;
        }
    }

    private async Task<TweakBackupRecord> CaptureBackupAsync(TweakDefinition tweak, CancellationToken ct)
    {
        var record = new TweakBackupRecord
        {
            TweakId = tweak.Id,
            TweakTitle = tweak.Title,
            CapturedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var op in tweak.Operations)
        {
            ct.ThrowIfCancellationRequested();
            switch (op)
            {
                case RegistryOperation reg:
                {
                    var current = _registry.ReadValue(reg.Hive, reg.View, reg.SubKey, reg.ValueName);
                    var effectiveType = current.DataType ?? reg.ValueType;
                    record.Entries.Add(new BackupEntry
                    {
                        Kind = BackupEntryKind.Registry,
                        TargetKey = $"{reg.Hive}\\{reg.SubKey}\\{reg.ValueName}",
                        Existed = current.Exists,
                        ValueType = effectiveType.ToString(),
                        SerializedValue = current.Exists ? SerializeValue(effectiveType, current.Value) : null,
                        Hive = reg.Hive,
                        View = reg.View,
                        SubKey = reg.SubKey,
                        ValueName = reg.ValueName
                    });
                    break;
                }
                case ServiceOperation svc:
                {
                    var mode = _services.GetStartMode(svc.ServiceName);
                    record.Entries.Add(new BackupEntry
                    {
                        Kind = BackupEntryKind.Service,
                        TargetKey = svc.ServiceName,
                        Existed = mode.HasValue,
                        SerializedValue = mode?.ToString()
                    });
                    break;
                }
                case ScheduledTaskOperation task:
                {
                    var enabled = await _tasks.IsTaskEnabledAsync(task.TaskPath, task.TaskName, ct).ConfigureAwait(false);
                    record.Entries.Add(new BackupEntry
                    {
                        Kind = BackupEntryKind.ScheduledTask,
                        TargetKey = $"{task.TaskPath}|{task.TaskName}",
                        Existed = enabled.HasValue,
                        SerializedValue = enabled?.ToString()
                    });
                    break;
                }
            }
        }

        return record;
    }

    private async Task ApplyOperationAsync(TweakOperation op, CancellationToken ct)
    {
        switch (op)
        {
            case RegistryOperation reg:
                _registry.WriteValue(reg.Hive, reg.View, reg.SubKey, reg.ValueName, reg.ValueType, reg.AppliedValue);
                break;
            case ServiceOperation svc:
                if (_services.Exists(svc.ServiceName))
                {
                    await _services.SetStartModeAsync(svc.ServiceName, svc.AppliedStartMode, ct).ConfigureAwait(false);
                }
                break;
            case ScheduledTaskOperation task:
                if (await _tasks.IsTaskEnabledAsync(task.TaskPath, task.TaskName, ct).ConfigureAwait(false) is not null)
                {
                    await _tasks.SetTaskEnabledAsync(task.TaskPath, task.TaskName, !task.DisableOnApply, ct).ConfigureAwait(false);
                }
                break;
            case CommandOperation cmd:
                var (exitCode, stdout, stderr) = await _commands.RunAsync(cmd.ApplyCommand, cmd.UsePowerShell, ct: ct).ConfigureAwait(false);
                if (exitCode != 0)
                {
                    var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
                    throw new InvalidOperationException($"Command failed (exit {exitCode}): {detail}");
                }
                break;
        }
    }

    private async Task RevertOperationToDefaultAsync(TweakOperation op, CancellationToken ct)
    {
        switch (op)
        {
            case RegistryOperation reg:
                if (reg.DefaultValue is null)
                {
                    _registry.DeleteValue(reg.Hive, reg.View, reg.SubKey, reg.ValueName);
                }
                else
                {
                    _registry.WriteValue(reg.Hive, reg.View, reg.SubKey, reg.ValueName, reg.ValueType, reg.DefaultValue);
                }
                break;
            case ServiceOperation svc:
                if (_services.Exists(svc.ServiceName))
                {
                    await _services.SetStartModeAsync(svc.ServiceName, svc.DefaultStartMode, ct).ConfigureAwait(false);
                }
                break;
            case ScheduledTaskOperation task:
                if (await _tasks.IsTaskEnabledAsync(task.TaskPath, task.TaskName, ct).ConfigureAwait(false) is not null)
                {
                    await _tasks.SetTaskEnabledAsync(task.TaskPath, task.TaskName, task.DisableOnApply, ct).ConfigureAwait(false);
                }
                break;
            case CommandOperation cmd when !string.IsNullOrWhiteSpace(cmd.RevertCommand):
                var (exitCode, stdout, stderr) = await _commands.RunAsync(cmd.RevertCommand, cmd.UsePowerShell, ct: ct).ConfigureAwait(false);
                if (exitCode != 0)
                {
                    var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
                    throw new InvalidOperationException($"Revert command failed (exit {exitCode}): {detail}");
                }
                break;
        }
    }

    private async Task<bool> RollbackExecutedOperationsAsync(
        IReadOnlyList<TweakOperation> executedOps,
        TweakBackupRecord preApplySnapshot)
    {
        var allSucceeded = true;
        var backupCursor = 0;
        var entryByOpIndex = new Dictionary<int, BackupEntry>();

        for (var i = 0; i < executedOps.Count; i++)
        {
            if (executedOps[i] is RegistryOperation or ServiceOperation or ScheduledTaskOperation
                && backupCursor < preApplySnapshot.Entries.Count)
            {
                entryByOpIndex[i] = preApplySnapshot.Entries[backupCursor++];
            }
        }

        for (var i = executedOps.Count - 1; i >= 0; i--)
        {
            try
            {
                if (executedOps[i] is CommandOperation cmd)
                {
                    if (!string.IsNullOrWhiteSpace(cmd.RevertCommand))
                    {
                        await RevertOperationToDefaultAsync(cmd, CancellationToken.None).ConfigureAwait(false);
                    }
                }
                else if (entryByOpIndex.TryGetValue(i, out var entry))
                {
                    await RestoreSingleBackupEntryAsync(entry, CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    private async Task RestoreFromBackupAsync(TweakBackupRecord backup, CancellationToken ct)
    {
        for (var i = backup.Entries.Count - 1; i >= 0; i--)
        {
            ct.ThrowIfCancellationRequested();
            await RestoreSingleBackupEntryAsync(backup.Entries[i], ct).ConfigureAwait(false);
        }
    }

    private async Task RestoreSingleBackupEntryAsync(BackupEntry entry, CancellationToken ct)
    {
        switch (entry.Kind)
        {
            case BackupEntryKind.Registry when entry.Hive.HasValue && entry.SubKey is not null && entry.ValueName is not null:
            {
                var view = entry.View ?? RegistryBitness.Registry64;
                if (!entry.Existed)
                {
                    _registry.DeleteValue(entry.Hive.Value, view, entry.SubKey, entry.ValueName);
                }
                else if (entry.ValueType is not null && Enum.TryParse<RegistryDataType>(entry.ValueType, out var dataType))
                {
                    var val = DeserializeValue(dataType, entry.SerializedValue);
                    _registry.WriteValue(entry.Hive.Value, view, entry.SubKey, entry.ValueName, dataType, val);
                }
                break;
            }
            case BackupEntryKind.Service when entry.Existed && Enum.TryParse<ServiceStartModeValue>(entry.SerializedValue, out var mode):
            {
                if (_services.Exists(entry.TargetKey))
                {
                    await _services.SetStartModeAsync(entry.TargetKey, mode, ct).ConfigureAwait(false);
                }
                break;
            }
            case BackupEntryKind.ScheduledTask when entry.Existed && bool.TryParse(entry.SerializedValue, out var wasEnabled):
            {
                var parts = entry.TargetKey.Split('|', 2);
                if (parts.Length == 2
                    && await _tasks.IsTaskEnabledAsync(parts[0], parts[1], ct).ConfigureAwait(false) is not null)
                {
                    await _tasks.SetTaskEnabledAsync(parts[0], parts[1], wasEnabled, ct).ConfigureAwait(false);
                }
                break;
            }
        }
    }

    private async Task RevertCommandsOnlyAsync(TweakDefinition tweak, CancellationToken ct)
    {
        var cmds = tweak.Operations.OfType<CommandOperation>().ToList();
        for (var i = cmds.Count - 1; i >= 0; i--)
        {
            ct.ThrowIfCancellationRequested();
            await RevertOperationToDefaultAsync(cmds[i], ct).ConfigureAwait(false);
        }
    }

    private Task LogOutcomeAsync(
        TweakDefinition tweak,
        AuditAction action,
        TweakState prevState,
        TweakState nextState,
        bool success,
        string message,
        CancellationToken ct) =>
        _audit.LogAsync(new AuditLogEntry
        {
            TweakId = tweak.Id,
            TweakTitle = tweak.Title,
            Action = action,
            PreviousState = prevState,
            ResultState = nextState,
            Success = success,
            Message = message
        }, ct);

    private async Task LogErrorSafeAsync(TweakDefinition tweak, TweakState prevState, string message)
    {
        try
        {
            await LogOutcomeAsync(tweak, AuditAction.Error, prevState, TweakState.Error, false, message, CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Never let audit I/O failures mask the primary error result.
        }
    }

    private static bool ValuesEqual(RegistryDataType dataType, object? actual, object? expected)
    {
        if (actual is null || expected is null) return Equals(actual, expected);

        return dataType switch
        {
            RegistryDataType.DWord => RegistryValueParser.TryParseInt32(actual, out var a32)
                && RegistryValueParser.TryParseInt32(expected, out var e32)
                && a32 == e32,
            RegistryDataType.QWord => RegistryValueParser.TryParseInt64(actual, out var a64)
                && RegistryValueParser.TryParseInt64(expected, out var e64)
                && a64 == e64,
            RegistryDataType.Binary or RegistryDataType.None => RegistryValueParser.TryParseBinary(actual, out var ab)
                && RegistryValueParser.TryParseBinary(expected, out var eb)
                && ab.SequenceEqual(eb),
            RegistryDataType.MultiString => NormalizeMultiString(actual) is { } aLines
                && NormalizeMultiString(expected) is { } eLines
                && aLines.SequenceEqual(eLines, StringComparer.OrdinalIgnoreCase),
            _ => string.Equals(RegistryValueParser.FormatInvariant(actual), RegistryValueParser.FormatInvariant(expected), StringComparison.OrdinalIgnoreCase)
        };
    }

    private static string[]? NormalizeMultiString(object value) => value switch
    {
        IEnumerable<string> seq => seq.ToArray(),
        string s => s.Split(["\r\n", "\n"], StringSplitOptions.None),
        _ => null
    };

    private static string SerializeValue(RegistryDataType dataType, object? value)
    {
        if (value is null) return string.Empty;
        return dataType switch
        {
            RegistryDataType.Binary or RegistryDataType.None when RegistryValueParser.TryParseBinary(value, out var bytes) =>
                Convert.ToHexString(bytes),
            RegistryDataType.MultiString when value is IEnumerable<string> lines =>
                System.Text.Json.JsonSerializer.Serialize(lines),
            RegistryDataType.DWord when RegistryValueParser.TryParseInt32(value, out var dw) =>
                dw.ToString(CultureInfo.InvariantCulture),
            RegistryDataType.QWord when RegistryValueParser.TryParseInt64(value, out var qw) =>
                qw.ToString(CultureInfo.InvariantCulture),
            _ => RegistryValueParser.FormatInvariant(value)
        };
    }

    private static object DeserializeValue(RegistryDataType dataType, string? serialized)
    {
        serialized ??= string.Empty;
        return dataType switch
        {
            RegistryDataType.DWord => RegistryValueParser.TryParseInt32(serialized, out var dw)
                ? dw
                : throw new InvalidDataException($"Corrupt DWord backup value '{serialized}'."),
            RegistryDataType.QWord => RegistryValueParser.TryParseInt64(serialized, out var qw)
                ? qw
                : throw new InvalidDataException($"Corrupt QWord backup value '{serialized}'."),
            RegistryDataType.Binary or RegistryDataType.None => RegistryValueParser.TryParseBinary(serialized, out var b)
                ? b
                : throw new InvalidDataException($"Corrupt Binary backup value '{serialized}'."),
            RegistryDataType.MultiString => System.Text.Json.JsonSerializer.Deserialize<string[]>(serialized) ?? Array.Empty<string>(),
            _ => serialized
        };
    }

    public void Dispose()
    {
        foreach (var gate in _tweakLocks.Values)
        {
            gate.Dispose();
        }
        _tweakLocks.Clear();
    }
}
