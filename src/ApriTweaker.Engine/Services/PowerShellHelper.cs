using System.Globalization;
using System.Text;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Operations;

namespace ApriTweaker.Engine.Services;

public static class PowerShellHelper
{
    public static string EscapeSingleQuoted(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value
            .Replace("'", "''")
            .Replace("\u2018", "'\u2018")
            .Replace("\u2019", "'\u2019")
            .Replace("\u201A", "'\u201A")
            .Replace("\u201B", "'\u201B");
    }

    public static string SanitizeComment(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text.Replace("\r", " ").Replace("\n", " ");
    }

    public static bool TryParseInt32(object? value, out int result) =>
        RegistryValueParser.TryParseInt32(value, out result);

    public static bool TryParseInt64(object? value, out long result) =>
        RegistryValueParser.TryParseInt64(value, out result);

    public static bool TryParseBinary(object? value, out byte[] bytes) =>
        RegistryValueParser.TryParseBinary(value, out bytes);

    public static string MapRegistryPsPath(RegistryHiveKind hive, string subKey)
    {
        var cleanSub = subKey.TrimStart('\\');
        return hive switch
        {
            RegistryHiveKind.LocalMachine => string.IsNullOrEmpty(cleanSub) ? "HKLM:\\" : $@"HKLM:\{cleanSub}",
            RegistryHiveKind.ClassesRoot => string.IsNullOrEmpty(cleanSub) ? @"Registry::HKEY_CLASSES_ROOT\" : $@"Registry::HKEY_CLASSES_ROOT\{cleanSub}",
            RegistryHiveKind.UsersDefault => string.IsNullOrEmpty(cleanSub) ? @"Registry::HKEY_USERS\.DEFAULT" : $@"Registry::HKEY_USERS\.DEFAULT\{cleanSub}",
            _ => string.IsNullOrEmpty(cleanSub) ? "HKCU:\\" : $@"HKCU:\{cleanSub}"
        };
    }

    public static string BuildScriptForTweak(TweakDefinition tweak, bool isRollback, bool stopOnError = true)
    {
        var sb = new StringBuilder();
        if (stopOnError)
        {
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
        }
        AppendTweakOperations(sb, tweak, isRollback);
        return sb.ToString();
    }

    public static void AppendTweakOperations(StringBuilder sb, TweakDefinition tweak, bool isRollback)
    {
        sb.AppendLine(CultureInfo.InvariantCulture, $"# --- {SanitizeComment(tweak.Title)} [{SanitizeComment(tweak.Id)}] ---");
        var ops = isRollback ? tweak.Operations.Reverse() : tweak.Operations;

        foreach (var op in ops)
        {
            switch (op)
            {
                case RegistryOperation reg:
                    AppendRegistryOperation(sb, reg, isRollback);
                    break;
                case ServiceOperation svc:
                    AppendServiceOperation(sb, svc, isRollback);
                    break;
                case ScheduledTaskOperation task:
                    AppendScheduledTaskOperation(sb, task, isRollback);
                    break;
                case CommandOperation cmd:
                    AppendCommandOperation(sb, cmd, isRollback);
                    break;
            }
        }
        sb.AppendLine();
    }

    private static void AppendRegistryOperation(StringBuilder sb, RegistryOperation reg, bool isRollback)
    {
        var targetValue = isRollback ? reg.DefaultValue : reg.AppliedValue;

        if (reg.View == RegistryBitness.Registry32
            || string.IsNullOrEmpty(reg.ValueName)
            || reg.ValueType is RegistryDataType.MultiString or RegistryDataType.None)
        {
            AppendDotNetRegistryOperation(sb, reg, targetValue);
            return;
        }

        var path = EscapeSingleQuoted(MapRegistryPsPath(reg.Hive, reg.SubKey));
        var name = EscapeSingleQuoted(reg.ValueName);

        if (targetValue is null)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"if (Test-Path -LiteralPath '{path}') {{ Remove-ItemProperty -LiteralPath '{path}' -Name '{name}' -ErrorAction SilentlyContinue }}");
            return;
        }

        sb.AppendLine(CultureInfo.InvariantCulture, $"if (-not (Test-Path -LiteralPath '{path}')) {{ New-Item -Path '{path}' -Force | Out-Null }}");
        var (psType, psVal) = FormatPsPropertyValue(reg.ValueType, targetValue);
        sb.AppendLine(CultureInfo.InvariantCulture, $"Set-ItemProperty -LiteralPath '{path}' -Name '{name}' -Value {psVal} -Type {psType} -Force");
    }

    private static void AppendDotNetRegistryOperation(StringBuilder sb, RegistryOperation reg, object? targetValue)
    {
        var hiveEnum = reg.Hive switch
        {
            RegistryHiveKind.LocalMachine => "LocalMachine",
            RegistryHiveKind.ClassesRoot => "ClassesRoot",
            RegistryHiveKind.UsersDefault => "Users",
            _ => "CurrentUser"
        };
        var cleanSub = reg.SubKey.TrimStart('\\');
        var resolvedSub = reg.Hive == RegistryHiveKind.UsersDefault
            ? (string.IsNullOrEmpty(cleanSub) ? ".DEFAULT" : $@".DEFAULT\{cleanSub}")
            : cleanSub;
        var viewEnum = reg.View == RegistryBitness.Registry32 ? "Registry32" : "Registry64";

        var subLit = EscapeSingleQuoted(resolvedSub);
        var valLit = EscapeSingleQuoted(reg.ValueName);

        sb.AppendLine(CultureInfo.InvariantCulture, $"$__base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::{hiveEnum}, [Microsoft.Win32.RegistryView]::{viewEnum})");
        sb.AppendLine("$__key = $null");
        sb.AppendLine("try {");
        if (targetValue is null)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"    $__key = $__base.OpenSubKey('{subLit}', $true)");
            sb.AppendLine(CultureInfo.InvariantCulture, $"    if ($null -ne $__key) {{ $__key.DeleteValue('{valLit}', $false) }}");
        }
        else
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"    $__key = $__base.CreateSubKey('{subLit}', $true)");
            sb.AppendLine(CultureInfo.InvariantCulture, $"    if ($null -eq $__key) {{ throw 'Failed to open or create registry subkey: {subLit}' }}");
            var (dotNetKind, dotNetExpr) = FormatDotNetRegistryValue(reg.ValueType, targetValue);
            sb.AppendLine(CultureInfo.InvariantCulture, $"    $__key.SetValue('{valLit}', {dotNetExpr}, [Microsoft.Win32.RegistryValueKind]::{dotNetKind})");
        }
        sb.AppendLine("} finally {");
        sb.AppendLine("    if ($null -ne $__key) { $__key.Dispose() }");
        sb.AppendLine("    $__base.Dispose()");
        sb.AppendLine("}");
    }

    private static (string PsType, string Literal) FormatPsPropertyValue(RegistryDataType dataType, object value) => dataType switch
    {
        RegistryDataType.DWord => ("DWord", TryParseInt32(value, out var dw)
            ? dw.ToString(CultureInfo.InvariantCulture)
            : throw new ArgumentException($"Invalid DWord value '{value}'.")),
        RegistryDataType.QWord => ("QWord", TryParseInt64(value, out var qw)
            ? qw.ToString(CultureInfo.InvariantCulture)
            : throw new ArgumentException($"Invalid QWord value '{value}'.")),
        RegistryDataType.ExpandString => ("ExpandString", $"'{EscapeSingleQuoted(RegistryValueParser.FormatInvariant(value))}'"),
        RegistryDataType.Binary => ("Binary", TryParseBinary(value, out var b)
            ? $"([byte[]]@({string.Join(",", b)}))"
            : throw new ArgumentException($"Invalid binary value '{value}'.")),
        _ => ("String", $"'{EscapeSingleQuoted(RegistryValueParser.FormatInvariant(value))}'")
    };

    private static (string Kind, string Expr) FormatDotNetRegistryValue(RegistryDataType dataType, object value) => dataType switch
    {
        RegistryDataType.DWord => ("DWord", TryParseInt32(value, out var dw)
            ? $"([int]{dw.ToString(CultureInfo.InvariantCulture)})"
            : throw new ArgumentException($"Invalid DWord value '{value}'.")),
        RegistryDataType.QWord => ("QWord", TryParseInt64(value, out var qw)
            ? $"([long]{qw.ToString(CultureInfo.InvariantCulture)})"
            : throw new ArgumentException($"Invalid QWord value '{value}'.")),
        RegistryDataType.ExpandString => ("ExpandString", $"'{EscapeSingleQuoted(RegistryValueParser.FormatInvariant(value))}'"),
        RegistryDataType.Binary => ("Binary", TryParseBinary(value, out var b)
            ? $"([byte[]]@({string.Join(",", b)}))"
            : throw new ArgumentException($"Invalid binary value '{value}'.")),
        RegistryDataType.None => ("None", TryParseBinary(value, out var nb)
            ? $"([byte[]]@({string.Join(",", nb)}))"
            : throw new ArgumentException($"Invalid REG_NONE value '{value}'.")),
        RegistryDataType.MultiString when value is IEnumerable<string> lines =>
            ("MultiString", $"([string[]]@({string.Join(",", lines.Select(l => $"'{EscapeSingleQuoted(l)}'"))}))"),
        RegistryDataType.MultiString when value is string multiStr =>
            ("MultiString", $"([string[]]@({string.Join(",", multiStr.Split(["\r\n", "\n"], StringSplitOptions.None).Select(l => $"'{EscapeSingleQuoted(l)}'"))}))"),
        _ => ("String", $"'{EscapeSingleQuoted(RegistryValueParser.FormatInvariant(value))}'")
    };

    private static void AppendServiceOperation(StringBuilder sb, ServiceOperation svc, bool isRollback)
    {
        var safeName = ServiceScHelper.ValidateServiceName(svc.ServiceName);
        var mode = isRollback ? svc.DefaultStartMode : svc.AppliedStartMode;
        var modeArg = ServiceScHelper.ToScModeArg(mode);
        var psName = EscapeSingleQuoted(safeName);

        sb.AppendLine(CultureInfo.InvariantCulture, $"if (Get-Service -Name '{psName}' -ErrorAction SilentlyContinue) {{");
        sb.AppendLine(CultureInfo.InvariantCulture, $"    sc.exe config '{psName}' start= {modeArg} | Out-Null");
        sb.AppendLine($"    if ($LASTEXITCODE -ne 0) {{ throw \"sc.exe config failed with exit code $LASTEXITCODE\" }}");
        if (mode == ServiceStartModeValue.Disabled)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"    Stop-Service -Name '{psName}' -Force -ErrorAction SilentlyContinue");
        }
        else if (mode == ServiceStartModeValue.Automatic)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"    Start-Service -Name '{psName}' -ErrorAction SilentlyContinue");
        }
        sb.AppendLine("}");
    }

    private static void AppendScheduledTaskOperation(StringBuilder sb, ScheduledTaskOperation task, bool isRollback)
    {
        var enable = isRollback ? task.DisableOnApply : !task.DisableOnApply;
        var verb = enable ? "Enable-ScheduledTask" : "Disable-ScheduledTask";
        var tPath = EscapeSingleQuoted(task.TaskPath);
        var tName = EscapeSingleQuoted(task.TaskName);
        sb.AppendLine(CultureInfo.InvariantCulture, $"{verb} -TaskPath '{tPath}' -TaskName '{tName}' -ErrorAction SilentlyContinue | Out-Null");
    }

    private static void AppendCommandOperation(StringBuilder sb, CommandOperation cmd, bool isRollback)
    {
        var raw = isRollback ? cmd.RevertCommand : cmd.ApplyCommand;
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (isRollback)
            {
                sb.AppendLine("# (No automatic rollback command for this step)");
            }
            return;
        }

        if (cmd.UsePowerShell)
        {
            sb.AppendLine("$global:LASTEXITCODE = 0");
            sb.AppendLine(raw);
            sb.AppendLine("if ($LASTEXITCODE -ne 0) { throw \"Command failed with exit code $LASTEXITCODE\" }");
            return;
        }

        var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
        sb.AppendLine(CultureInfo.InvariantCulture, $"$__cmd = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String('{b64}'))");
        sb.AppendLine("$__cmdExe = [System.IO.Path]::Combine([Environment]::GetFolderPath([Environment+SpecialFolder]::System), 'cmd.exe')");
        sb.AppendLine("$__psi = New-Object System.Diagnostics.ProcessStartInfo $__cmdExe, ('/d /c ' + $__cmd)");
        sb.AppendLine("$__psi.UseShellExecute = $false");
        sb.AppendLine("$__p = [System.Diagnostics.Process]::Start($__psi)");
        sb.AppendLine("try {");
        sb.AppendLine("    $__p.WaitForExit()");
        sb.AppendLine("    $__code = $__p.ExitCode");
        sb.AppendLine("} finally {");
        sb.AppendLine("    if ($null -ne $__p) { $__p.Dispose() }");
        sb.AppendLine("}");
        sb.AppendLine("if ($__code -ne 0) { throw \"CMD command failed with exit code $__code\" }");
    }
}
