using ApriTweaker.Core.Enums;

namespace ApriTweaker.Core.Models;

public sealed record TweakChoiceOption(
    object Value,
    string LabelRu,
    string LabelEn);

public sealed record TweakDefinition
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public string? Details { get; init; }
    public required TweakCategory Category { get; init; }
    public required string Subcategory { get; init; }
    public required TweakRiskLevel RiskLevel { get; init; }
    public TweakImpactFlags ImpactFlags { get; init; } = TweakImpactFlags.None;
    public int MinWindowsBuild { get; init; } = 19041;
    public int? MaxWindowsBuild { get; init; }
    public bool ExcludeFromStore { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyList<TweakChoiceOption> Choices { get; init; } = [];
    public required IReadOnlyList<TweakOperation> Operations { get; init; }

    public bool HasChoices => Choices.Count > 0;

    public bool RequiresAdmin => ImpactFlags.HasFlag(TweakImpactFlags.RequiresAdmin)
        || Operations.Any(op =>
            (op is RegistryOperation reg && reg.Hive is RegistryHiveKind.LocalMachine or RegistryHiveKind.ClassesRoot or RegistryHiveKind.UsersDefault)
            || op is ServiceOperation
            || op is ScheduledTaskOperation);

    public bool RequiresRestart => ImpactFlags.HasFlag(TweakImpactFlags.RequiresRestart);
    public bool RequiresExplorerRestart => ImpactFlags.HasFlag(TweakImpactFlags.RequiresExplorerRestart);
}

public sealed record TweakStatusSnapshot(
    string TweakId,
    TweakState State,
    string? ErrorMessage = null);

public sealed record TweakExecutionResult(
    string TweakId,
    bool Success,
    TweakState PreviousState,
    TweakState ResultingState,
    string Message,
    bool BackupCreated = false);
