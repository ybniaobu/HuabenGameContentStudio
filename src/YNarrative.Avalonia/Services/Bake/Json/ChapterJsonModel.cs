using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// {chapter_id}.json 的顶层模型。
/// </summary>
public sealed class ChapterJsonModel
{
    [JsonPropertyName("chapter_uid")]
    public required string ChapterUid { get; init; }

    [JsonPropertyName("chapter_id")]
    public required string ChapterId { get; init; }

    [JsonPropertyName("scenes")]
    public required Dictionary<string, ChapterSceneJsonModel> Scenes { get; init; }

    [JsonPropertyName("lines")]
    public required Dictionary<string, ChapterLineJsonModel> Lines { get; init; }

    [JsonPropertyName("line_links")]
    public required Dictionary<string, List<ChapterLineLinkJsonModel>> LineLinks { get; init; }
}

public sealed class ChapterSceneJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("entry_line")]
    public required string EntryLine { get; init; }
}

public sealed class ChapterLineJsonModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("display_type")]
    public required string DisplayType { get; init; }

    [JsonPropertyName("flow_type")]
    public required string FlowType { get; init; }

    [JsonPropertyName("character_uid")]
    public string? CharacterUid { get; init; }

    [JsonPropertyName("once")]
    public required bool Once { get; init; }

    [JsonPropertyName("visible_if")]
    public string? VisibleIf { get; init; }

    [JsonPropertyName("enabled_if")]
    public string? EnabledIf { get; init; }

    [JsonPropertyName("texts")]
    public required Dictionary<string, string> Texts { get; init; }
}

public sealed class ChapterLineLinkJsonModel
{
    [JsonPropertyName("uid")]
    public required string Uid { get; init; }

    [JsonPropertyName("to_line")]
    public required string ToLine { get; init; }

    [JsonPropertyName("seq")]
    public required int Seq { get; init; }
}
