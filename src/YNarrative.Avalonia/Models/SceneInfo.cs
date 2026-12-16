using System;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>scenes</c> 表中的一条场景记录。
/// </summary>
/// <remarks>
/// 该类型是场景表的领域数据，保存在 ProjectSessionService 的场景数据中。
/// </remarks>
public sealed class SceneInfo : IKeyedEntity
{
    public long Uid { get; init; }
    public string Id { get; set; } = string.Empty;
    public long? ChapterUid { get; set; }
    public string ChapterId { get; set; } = string.Empty;
    public long? EntryLineUid { get; set; }
    public string EntryLineId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public SceneType Type { get; set; } = SceneType.Main;
    public string Description { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public float PosX { get; set; }
    public float PosY { get; set; }
    public Status Status { get; set; } = Status.Draft;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
