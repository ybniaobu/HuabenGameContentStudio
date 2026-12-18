using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// narrative.json 的顶层模型。
/// </summary>
public sealed class NarrativeJsonModel
{
    [JsonPropertyName("project")]
    public required NarrativeProjectJsonModel Project { get; init; }

    [JsonPropertyName("chapters")]
    public required Dictionary<string, NarrativeChapterJsonModel> Chapters { get; init; }

    [JsonPropertyName("characters")]
    public required Dictionary<string, NarrativeCharacterJsonModel> Characters { get; init; }

    [JsonPropertyName("variables")]
    public required Dictionary<string, object> Variables { get; init; }

    [JsonPropertyName("conditions")]
    public required Dictionary<string, object> Conditions { get; init; }

    [JsonPropertyName("effects")]
    public required Dictionary<string, object> Effects { get; init; }
}

public sealed class NarrativeProjectJsonModel
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("version")]
    public required string Version { get; init; }

    [JsonPropertyName("default_locale")]
    public required string DefaultLocale { get; init; }

    [JsonPropertyName("locale")]
    public required List<LocaleJsonModel> Locale { get; init; }

    [JsonPropertyName("output_format")]
    public required string OutputFormat { get; init; }

    [JsonPropertyName("runtime_layout")]
    public required string RuntimeLayout { get; init; }

    [JsonPropertyName("binary_layout")]
    public required string BinaryLayout { get; init; }
}

public sealed class LocaleJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("display_name")]
    public required string DisplayName { get; init; }
}

public sealed class NarrativeChapterJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("title")]
    public required Dictionary<string, string> Title { get; init; }
}

public sealed class NarrativeCharacterJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required Dictionary<string, string> Name { get; init; }

    [JsonPropertyName("portrait")]
    public string? Portrait { get; init; }

    [JsonPropertyName("color")]
    public string? Color { get; init; }
}
