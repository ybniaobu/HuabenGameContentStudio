using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Huaben.Desktop.Services;

/// <summary>
/// dialogue_{chapter_id}.json 的顶层模型。
/// </summary>
public sealed class ChapterJsonModel
{
    [JsonPropertyName("chapter_uid")]
    public required string ChapterUid { get; init; }

    [JsonPropertyName("chapter_id")]
    public required string ChapterId { get; init; }

    [JsonPropertyName("scenes")]
    public required Dictionary<string, SceneJsonModel> Scenes { get; init; }

    [JsonPropertyName("lines")]
    public required Dictionary<string, LineJsonModel> Lines { get; init; }

    [JsonPropertyName("line_links")]
    public required Dictionary<string, List<LineLinkJsonModel>> LineLinks { get; init; }
}

public sealed class SceneJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("entry_line")]
    public required string EntryLine { get; init; }
}

public sealed class LineJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }
    
    [JsonPropertyName("character_uid")]
    public string? CharacterUid { get; init; }

    [JsonPropertyName("display_type")]
    public required string DisplayType { get; init; }

    [JsonPropertyName("flow_type")]
    public required string FlowType { get; init; }

    [JsonPropertyName("once")]
    public required bool Once { get; init; }

    [JsonPropertyName("visible_if")]
    public string? VisibleIf { get; init; }

    [JsonPropertyName("enabled_if")]
    public string? EnabledIf { get; init; }

    [JsonPropertyName("texts")]
    public required Dictionary<string, string> Texts { get; init; }
}

public sealed class LineLinkJsonModel
{
    [JsonPropertyName("uid")]
    public required string Uid { get; init; }

    [JsonPropertyName("to_line")]
    public required string ToLine { get; init; }
}
