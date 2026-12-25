using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Huaben.Desktop.Services;

/// <summary>
/// dialogue_global.json 的顶层模型。
/// </summary>
public sealed class GlobalJsonModel
{
    [JsonPropertyName("project")]
    public required ProjectJsonModel Project { get; init; }

    [JsonPropertyName("chapters")]
    public required List<ChaptersJsonModel> Chapters { get; init; }

    [JsonPropertyName("characters")]
    public required List<CharactersJsonModel> Characters { get; init; }
    
    // TODO：第二批 variables、conditions、effects 再改。暂时 Dictionary<string, object>

    [JsonPropertyName("variables")]
    public required Dictionary<string, object> Variables { get; init; }

    [JsonPropertyName("conditions")]
    public required Dictionary<string, object> Conditions { get; init; }

    [JsonPropertyName("effects")]
    public required Dictionary<string, object> Effects { get; init; }
}

public sealed class ProjectJsonModel
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("author")]
    public required string Author { get; init; }

    [JsonPropertyName("version")]
    public required string Version { get; init; }

    [JsonPropertyName("default_locale")]
    public required string DefaultLocale { get; init; }
    
    [JsonPropertyName("fallback_locale")]
    public required string FallbackLocale { get; init; }

    [JsonPropertyName("output_format")]
    public required string OutputFormat { get; init; }

    [JsonPropertyName("runtime_layout")]
    public required string RuntimeLayout { get; init; }

    [JsonPropertyName("binary_layout")]
    public required string BinaryLayout { get; init; }
}

public sealed class ChaptersJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }
    
    [JsonPropertyName("title")]
    public required Dictionary<string, string> Title { get; init; }
}

public sealed class CharactersJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }
    
    [JsonPropertyName("name")]
    public required Dictionary<string, string> Name { get; init; }

    [JsonPropertyName("portrait")]
    public string? Portrait { get; init; }

    [JsonPropertyName("color")]
    public string? Color { get; init; }
    
    [JsonPropertyName("type")]
    public required string Type { get; init; }
}
