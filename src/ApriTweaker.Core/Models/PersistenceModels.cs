using System.Globalization;
using ApriTweaker.Core.Enums;

namespace ApriTweaker.Core.Models;

public enum BackupEntryKind
{
    Registry,
    Service,
    ScheduledTask
}

public sealed class BackupEntry
{
    public BackupEntryKind Kind { get; set; }
    public string TargetKey { get; set; } = string.Empty;
    public bool Existed { get; set; }
    public string? ValueType { get; set; }
    public string? SerializedValue { get; set; }
    public RegistryHiveKind? Hive { get; set; }
    public RegistryBitness? View { get; set; }
    public string? SubKey { get; set; }
    public string? ValueName { get; set; }
}

public sealed class TweakBackupRecord
{
    public string TweakId { get; set; } = string.Empty;
    public string TweakTitle { get; set; } = string.Empty;
    public DateTimeOffset CapturedAtUtc { get; set; }
    public List<BackupEntry> Entries { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public string CapturedLocalDisplay => CapturedAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
}

public sealed class AuditLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;

    [System.Text.Json.Serialization.JsonIgnore]
    public string LocalTimeDisplay => TimestampUtc.ToLocalTime().ToString("dd.MM HH:mm:ss", CultureInfo.InvariantCulture);
    public string TweakId { get; set; } = string.Empty;
    public string TweakTitle { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public TweakState PreviousState { get; set; }
    public TweakState ResultState { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class TweakProfile
{
    public string Name { get; set; } = "Custom Profile";
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string AppVersion { get; set; } = "1.0.0";
    public List<string> TweakIds { get; set; } = [];
    public Dictionary<string, string>? ChoiceValues { get; set; }
}

public sealed record TweakPreset(
    string Id,
    string Name,
    string Description,
    string AccentHint,
    TweakRiskLevel MaxRisk,
    IReadOnlyList<string> TweakIds);
