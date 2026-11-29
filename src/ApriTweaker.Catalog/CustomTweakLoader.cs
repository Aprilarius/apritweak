using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Catalog;

public sealed class CustomChoiceDto
{
    public JsonElement Value { get; set; }
    public string LabelRu { get; set; } = string.Empty;
    public string LabelEn { get; set; } = string.Empty;
}

public sealed class CustomTweakFileDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Details { get; set; }
    public TweakCategory Category { get; set; } = TweakCategory.System;
    public string Subcategory { get; set; } = "Пользовательские";
    public TweakRiskLevel RiskLevel { get; set; } = TweakRiskLevel.Moderate;
    public TweakImpactFlags ImpactFlags { get; set; } = TweakImpactFlags.None;
    public int MinWindowsBuild { get; set; } = 19041;
    public int? MaxWindowsBuild { get; set; }
    public List<string>? Tags { get; set; } = [];
    public List<CustomChoiceDto>? Choices { get; set; }
    public List<CustomOperationDto>? Operations { get; set; } = [];
}

public sealed class CustomOperationDto
{
    public string? Kind { get; set; } = "Registry";
    public RegistryHiveKind Hive { get; set; } = RegistryHiveKind.CurrentUser;
    public RegistryBitness View { get; set; } = RegistryBitness.Registry64;
    public string SubKey { get; set; } = string.Empty;
    public string? ValueName { get; set; } = string.Empty;
    public RegistryDataType ValueType { get; set; } = RegistryDataType.DWord;
    public JsonElement? AppliedValue { get; set; }
    public JsonElement? DefaultValue { get; set; }

    public string ServiceName { get; set; } = string.Empty;
    public ServiceStartModeValue AppliedStartMode { get; set; } = ServiceStartModeValue.Disabled;
    public ServiceStartModeValue DefaultStartMode { get; set; } = ServiceStartModeValue.Manual;

    public string TaskPath { get; set; } = string.Empty;
    public string TaskName { get; set; } = string.Empty;
    public bool DisableOnApply { get; set; } = true;

    public string ApplyCommand { get; set; } = string.Empty;
    public string RevertCommand { get; set; } = string.Empty;
    public string? DetectCommand { get; set; }
    public string? ExpectedAppliedOutput { get; set; }
    public bool UsePowerShell { get; set; } = true;
}

public static class CustomTweakLoader
{
    private static readonly string[] DisallowedHivePrefixes =
    [
        "HKLM\\", "HKEY_LOCAL_MACHINE\\",
        "HKCU\\", "HKEY_CURRENT_USER\\",
        "HKCR\\", "HKEY_CLASSES_ROOT\\",
        "HKU\\", "HKEY_USERS\\"
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string GetDefaultDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "ApriTweaker", "CustomTweaks");
    }

    public static void EnsureSampleTemplateExists(string? directory = null)
    {
        var dir = directory ?? GetDefaultDirectory();
        Directory.CreateDirectory(dir);
        var samplePath = Path.Combine(dir, "example.sample.json");
        if (File.Exists(samplePath)) return;

        const string sample = """
            [
              {
                "Id": "custom-sample-example",
                "Title": "Example Custom Tweak (Rename & remove .sample to activate)",
                "Description": "Template showing how to add a custom reversible registry tweak to ApriTweaker.",
                "Category": "System",
                "Subcategory": "Custom JSON",
                "RiskLevel": "Safe",
                "ImpactFlags": "RequiresExplorerRestart",
                "Tags": ["custom", "example"],
                "Operations": [
                  {
                    "Kind": "Registry",
                    "Hive": "CurrentUser",
                    "SubKey": "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced",
                    "ValueName": "ShowEncryptCompressedColor",
                    "ValueType": "DWord",
                    "AppliedValue": 1,
                    "DefaultValue": 0
                  }
                ]
              }
            ]
            """;
        File.WriteAllText(samplePath, sample);
    }

    public static (IReadOnlyList<TweakDefinition> Tweaks, IReadOnlyList<string> Warnings) LoadFromDirectory(
        string? directory = null,
        IEnumerable<string>? reservedIds = null)
    {
        var dir = directory ?? GetDefaultDirectory();
        if (!Directory.Exists(dir))
        {
            return ([], []);
        }

        var seenIds = new HashSet<string>(reservedIds ?? [], StringComparer.OrdinalIgnoreCase);
        var result = new List<TweakDefinition>();
        var warnings = new List<string>();

        foreach (var file in Directory.EnumerateFiles(dir, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            if (file.EndsWith(".sample.json", StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                var json = File.ReadAllText(file);
                if (string.IsNullOrWhiteSpace(json)) continue;

                var dtos = DeserializeDtos(json);
                foreach (var dto in dtos)
                {
                    if (!TryConvert(dto, Path.GetFileName(file), seenIds, out var tweak, out var error))
                    {
                        warnings.Add(error!);
                        continue;
                    }

                    seenIds.Add(tweak!.Id);
                    result.Add(tweak);
                }
            }
            catch (Exception ex)
            {
                warnings.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        return (result, warnings);
    }

    private static List<CustomTweakFileDto> DeserializeDtos(string json)
    {
        var trimmed = json.TrimStart();
        if (trimmed.StartsWith('['))
        {
            return JsonSerializer.Deserialize<List<CustomTweakFileDto>>(json, JsonOptions) ?? [];
        }

        var single = JsonSerializer.Deserialize<CustomTweakFileDto>(json, JsonOptions);
        return single is not null ? [single] : [];
    }

    private static bool TryConvert(
        CustomTweakFileDto? dto,
        string fileName,
        HashSet<string> seenIds,
        out TweakDefinition? definition,
        out string? error)
    {
        definition = null;
        if (dto is null)
        {
            error = $"{fileName}: null tweak object encountered.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(dto.Id) || string.IsNullOrWhiteSpace(dto.Title))
        {
            error = $"{fileName}: custom tweak is missing 'Id' or 'Title'.";
            return false;
        }

        var id = dto.Id.Trim();
        if (seenIds.Contains(id))
        {
            error = $"{fileName}: duplicate or built-in colliding Id '{id}'.";
            return false;
        }

        if (dto.MinWindowsBuild <= 0 || (dto.MaxWindowsBuild.HasValue && dto.MaxWindowsBuild.Value < dto.MinWindowsBuild))
        {
            error = $"{fileName} ({id}): invalid MinWindowsBuild/MaxWindowsBuild range.";
            return false;
        }

        if (dto.Operations is null || dto.Operations.Count == 0)
        {
            error = $"{fileName} ({id}): Custom tweak must define at least one operation.";
            return false;
        }

        try
        {
            var ops = new List<TweakOperation>();
            var hasCommand = false;
            var inferredAdmin = false;

            foreach (var opDto in dto.Operations)
            {
                if (opDto is null || string.IsNullOrWhiteSpace(opDto.Kind))
                {
                    error = $"{fileName} ({id}): Operation is missing 'Kind'.";
                    return false;
                }

                switch (opDto.Kind.Trim().ToLowerInvariant())
                {
                    case "registry":
                    {
                        var cleanSubKey = NormalizeSubKey(opDto.SubKey);
                        if (string.IsNullOrWhiteSpace(cleanSubKey) || !opDto.AppliedValue.HasValue)
                        {
                            error = $"{fileName} ({id}): Registry operation requires valid SubKey and AppliedValue.";
                            return false;
                        }
                        if (ContainsBlockedSecurityToken(cleanSubKey) || ContainsBlockedSecurityToken(opDto.ValueName))
                        {
                            error = $"{fileName} ({id}): Protected Windows Defender / Tamper Protection targets are blocked.";
                            return false;
                        }

                        if (!Enum.IsDefined(opDto.Hive) || !Enum.IsDefined(opDto.View) || !Enum.IsDefined(opDto.ValueType))
                        {
                            error = $"{fileName} ({id}): Registry operation contains an undefined enum value (Hive/View/ValueType).";
                            return false;
                        }

                        var applied = ConvertJsonValue(opDto.AppliedValue.Value, opDto.ValueType);
                        var defVal = opDto.DefaultValue.HasValue && opDto.DefaultValue.Value.ValueKind != JsonValueKind.Null
                            ? ConvertJsonValue(opDto.DefaultValue.Value, opDto.ValueType)
                            : null;
                        ops.Add(new RegistryOperation(
                            opDto.Hive,
                            cleanSubKey,
                            opDto.ValueName ?? string.Empty,
                            opDto.ValueType,
                            applied,
                            defVal,
                            opDto.View));
                        if (opDto.Hive is RegistryHiveKind.LocalMachine or RegistryHiveKind.ClassesRoot or RegistryHiveKind.UsersDefault)
                        {
                            inferredAdmin = true;
                        }
                        break;
                    }
                    case "service":
                    {
                        var svcName = ValidateCustomServiceName(opDto.ServiceName);
                        if (ContainsBlockedSecurityToken(svcName))
                        {
                            error = $"{fileName} ({id}): Protected security service '{svcName}' cannot be modified.";
                            return false;
                        }
                        if (!Enum.IsDefined(opDto.AppliedStartMode) || !Enum.IsDefined(opDto.DefaultStartMode))
                        {
                            error = $"{fileName} ({id}): Service operation contains an undefined start mode.";
                            return false;
                        }

                        ops.Add(new ServiceOperation(svcName, opDto.AppliedStartMode, opDto.DefaultStartMode));
                        inferredAdmin = true;
                        break;
                    }
                    case "task":
                    {
                        if (string.IsNullOrWhiteSpace(opDto.TaskPath) || string.IsNullOrWhiteSpace(opDto.TaskName))
                        {
                            error = $"{fileName} ({id}): Task operation requires TaskPath and TaskName.";
                            return false;
                        }
                        if (ContainsBlockedSecurityToken(opDto.TaskPath) || ContainsBlockedSecurityToken(opDto.TaskName))
                        {
                            error = $"{fileName} ({id}): Protected security scheduled task targets are blocked.";
                            return false;
                        }
                        ops.Add(new ScheduledTaskOperation(opDto.TaskPath.Trim(), opDto.TaskName.Trim(), opDto.DisableOnApply));
                        inferredAdmin = true;
                        break;
                    }
                    case "command":
                    {
                        if (string.IsNullOrWhiteSpace(opDto.ApplyCommand))
                        {
                            error = $"{fileName} ({id}): Command operation requires ApplyCommand.";
                            return false;
                        }
                        if (ContainsBlockedSecurityToken(opDto.ApplyCommand)
                            || ContainsBlockedSecurityToken(opDto.RevertCommand)
                            || ContainsBlockedSecurityToken(opDto.DetectCommand))
                        {
                            error = $"{fileName} ({id}): Protected security command targets are blocked.";
                            return false;
                        }
                        ops.Add(new CommandOperation(
                            opDto.ApplyCommand,
                            opDto.RevertCommand ?? string.Empty,
                            opDto.DetectCommand,
                            opDto.ExpectedAppliedOutput,
                            opDto.UsePowerShell,
                            AllowAutoDetect: false));
                        hasCommand = true;
                        break;
                    }
                    default:
                        error = $"{fileName} ({id}): Unsupported operation kind '{opDto.Kind}'.";
                        return false;
                }
            }

            if (!Enum.IsDefined(dto.Category) || !Enum.IsDefined(dto.RiskLevel))
            {
                error = $"{fileName} ({id}): Undefined Category or RiskLevel enum value.";
                return false;
            }

            List<TweakChoiceOption>? choices = null;
            if (dto.Choices is { Count: > 0 } && ops.FirstOrDefault() is RegistryOperation primaryReg)
            {
                choices = [];
                foreach (var c in dto.Choices)
                {
                    if (c is null || (string.IsNullOrWhiteSpace(c.LabelRu) && string.IsNullOrWhiteSpace(c.LabelEn))) continue;
                    var convertedVal = ConvertJsonValue(c.Value, primaryReg.ValueType);
                    var labelRu = string.IsNullOrWhiteSpace(c.LabelRu) ? c.LabelEn!.Trim() : c.LabelRu.Trim();
                    var labelEn = string.IsNullOrWhiteSpace(c.LabelEn) ? labelRu : c.LabelEn.Trim();
                    choices.Add(new TweakChoiceOption(convertedVal, labelRu, labelEn));
                }
                if (choices.Count == 0) choices = null;
            }

            var effectiveRisk = hasCommand && dto.RiskLevel < TweakRiskLevel.Advanced
                ? TweakRiskLevel.Advanced
                : dto.RiskLevel;
            var effectiveFlags = inferredAdmin
                ? dto.ImpactFlags | TweakImpactFlags.RequiresAdmin
                : dto.ImpactFlags;

            definition = new TweakDefinition
            {
                Id = id,
                Title = dto.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? dto.Title.Trim() : dto.Description.Trim(),
                Details = dto.Details,
                Category = dto.Category,
                Subcategory = string.IsNullOrWhiteSpace(dto.Subcategory) ? "Custom JSON" : dto.Subcategory.Trim(),
                RiskLevel = effectiveRisk,
                ImpactFlags = effectiveFlags,
                MinWindowsBuild = dto.MinWindowsBuild,
                MaxWindowsBuild = dto.MaxWindowsBuild,
                Tags = (dto.Tags ?? []).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList(),
                Choices = choices ?? [],
                Operations = ops
            };
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = $"{fileName} ({id}): {ex.Message}";
            return false;
        }
    }

    private static string NormalizeSubKey(string? subKey)
    {
        if (string.IsNullOrWhiteSpace(subKey)) return string.Empty;
        var clean = subKey.Trim();
        foreach (var prefix in DisallowedHivePrefixes)
        {
            if (clean.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                clean = clean[prefix.Length..];
                break;
            }
        }
        return clean.Trim('\\');
    }

    private static string ValidateCustomServiceName(string? name) =>
        SecurityGuard.ValidateServiceName(name);

    private static bool ContainsBlockedSecurityToken(string? text) =>
        SecurityGuard.ContainsBlockedSecurityToken(text);

    private static object ConvertJsonValue(JsonElement element, RegistryDataType valueType)
    {
        switch (valueType)
        {
            case RegistryDataType.DWord:
            {
                if (element.ValueKind == JsonValueKind.Number)
                {
                    return element.TryGetInt32(out var i)
                        ? i
                        : unchecked((int)element.GetUInt32());
                }
                var raw = element.ToString().Trim();
                if (raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    return unchecked((int)uint.Parse(raw[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                }
                return unchecked((int)long.Parse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture));
            }
            case RegistryDataType.QWord:
            {
                if (element.ValueKind == JsonValueKind.Number)
                {
                    return element.TryGetInt64(out var l)
                        ? l
                        : unchecked((long)element.GetUInt64());
                }
                var raw = element.ToString().Trim();
                if (raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    return unchecked((long)ulong.Parse(raw[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                }
                return long.Parse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture);
            }
            case RegistryDataType.Binary or RegistryDataType.None:
            {
                if (element.ValueKind == JsonValueKind.Array)
                {
                    return element.EnumerateArray().Select(e => e.GetByte()).ToArray();
                }
                var raw = (element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString())?.Trim() ?? string.Empty;
                if (RegistryValueParser.TryParseBinary(raw, out var bytes))
                {
                    return bytes;
                }
                throw new FormatException($"Invalid binary value '{raw}'.");
            }
            case RegistryDataType.MultiString when element.ValueKind == JsonValueKind.Array:
                return element.EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToArray();
            case RegistryDataType.MultiString:
                var multiText = element.ValueKind == JsonValueKind.String ? (element.GetString() ?? string.Empty) : element.ToString();
                return multiText.Split(["\r\n", "\n"], StringSplitOptions.None);
            default:
                return element.ValueKind == JsonValueKind.String ? (element.GetString() ?? string.Empty) : element.ToString();
        }
    }
}
