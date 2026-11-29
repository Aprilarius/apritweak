using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Core.Models;

public abstract record TweakOperation
{
    public abstract string DescribeTarget();
}

public sealed record RegistryOperation(
    RegistryHiveKind Hive,
    string SubKey,
    string ValueName,
    RegistryDataType ValueType,
    object AppliedValue,
    object? DefaultValue = null,
    RegistryBitness View = RegistryBitness.Registry64) : TweakOperation
{
    public override string DescribeTarget()
    {
        var hiveShort = Hive switch
        {
            RegistryHiveKind.CurrentUser => "HKCU",
            RegistryHiveKind.LocalMachine => "HKLM",
            RegistryHiveKind.ClassesRoot => "HKCR",
            RegistryHiveKind.UsersDefault => @"HKU\.DEFAULT",
            _ => Hive.ToString()
        };
        return $"{hiveShort}\\{SubKey}\\{ValueName} = {RegistryValueParser.FormatInvariant(AppliedValue)}";
    }
}

public sealed record ServiceOperation(
    string ServiceName,
    ServiceStartModeValue AppliedStartMode,
    ServiceStartModeValue DefaultStartMode = ServiceStartModeValue.Manual) : TweakOperation
{
    public override string DescribeTarget() =>
        $"Service: {ServiceName} -> {AppliedStartMode}";
}

public sealed record ScheduledTaskOperation(
    string TaskPath,
    string TaskName,
    bool DisableOnApply = true) : TweakOperation
{
    public override string DescribeTarget() =>
        $"Task: {TaskPath}{TaskName} -> {(DisableOnApply ? "Disabled" : "Enabled")}";
}

public sealed record CommandOperation(
    string ApplyCommand,
    string RevertCommand,
    string? DetectCommand = null,
    string? ExpectedAppliedOutput = null,
    bool UsePowerShell = true,
    bool AllowAutoDetect = true) : TweakOperation
{
    public override string DescribeTarget() =>
        $"{(UsePowerShell ? "PowerShell" : "CMD")}: {ApplyCommand}";
}
