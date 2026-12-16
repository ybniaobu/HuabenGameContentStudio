using System;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>chapters</c> 表中的一条章节记录。
/// </summary>
/// <remarks>
/// 该类型是章节表的领域数据，保存在 ProjectSessionService 的章节数据中。
/// </remarks>
public sealed class ChapterInfo : IKeyedEntity
{
    public long Uid { get; init; }
    public string Id { get; set; } = String.Empty;
    public string Title { get; set; } = String.Empty;
    public string Description { get; set; } = String.Empty;
    public string Note { get; set; } = String.Empty;
    public Status Status { get; set; } = Status.Draft;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}