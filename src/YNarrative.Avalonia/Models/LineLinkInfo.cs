using System;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>line_links</c> 表中的一条台词连线。
/// </summary>
/// <remarks>
/// 该类型是台词连线表的领域数据，保存在 ProjectSessionService 的台词连线数据中。
/// </remarks>
public sealed class LineLinkInfo : IUidEntity
{
    public long Uid { get; init; }
    public long? ChapterUid { get; set; }
    public string ChapterId { get; set; } = string.Empty;
    public long? SceneUid { get; set; }
    public string SceneId { get; set; } = string.Empty;
    public long? FromLineUid { get; set; }
    public string FromLineId { get; set; } = string.Empty;
    public long? ToLineUid { get; set; }
    public string ToLineId { get; set; } = string.Empty;
    public int Seq { get; set; } = 1;
    public string Label { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public LinkStyle Style { get; set; } = LinkStyle.Solid;
}
