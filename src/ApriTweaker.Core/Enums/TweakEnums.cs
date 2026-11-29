namespace ApriTweaker.Core.Enums;

public enum TweakCategory
{
    Privacy,
    AiAndDebloat,
    Interface,
    Performance,
    Services,
    Network,
    Security,
    System
}

public enum TweakRiskLevel
{
    Safe,
    Moderate,
    Advanced,
    Expert
}

public enum TweakState
{
    Unknown,
    Default,
    Applied,
    Custom,
    Unsupported,
    Error
}

[Flags]
public enum TweakImpactFlags
{
    None = 0,
    RequiresAdmin = 1 << 0,
    RequiresRestart = 1 << 1,
    RequiresExplorerRestart = 1 << 2,
    RequiresSignOut = 1 << 3
}

public enum RegistryHiveKind
{
    CurrentUser,
    LocalMachine,
    ClassesRoot,
    UsersDefault
}

public enum RegistryBitness
{
    Registry64,
    Registry32
}

public enum RegistryDataType
{
    DWord,
    QWord,
    String,
    ExpandString,
    Binary,
    MultiString,
    None
}

public enum ServiceStartModeValue
{
    Automatic = 2,
    Manual = 3,
    Disabled = 4
}

public enum AuditAction
{
    Apply,
    Revert,
    RestorePoint,
    PresetApply,
    ProfileImport,
    Error
}
