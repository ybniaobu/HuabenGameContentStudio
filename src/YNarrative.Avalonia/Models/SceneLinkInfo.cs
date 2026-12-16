namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>scene_links</c> 表中的一条场景连线记录。
/// </summary>
/// <remarks>
/// 该类型是场景连线表的领域数据，保存在 ProjectSessionService 的场景连线数据中。
/// </remarks>
public sealed class SceneLinkInfo : IUidEntity
{
    public long Uid { get; init; }
    public long? ChapterUid { get; set; }
    public string ChapterId { get; set; } = string.Empty;
    public long? FromSceneUid { get; set; }
    public string FromSceneId { get; set; } = string.Empty;
    public long? ToSceneUid { get; set; }
    public string ToSceneId { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public LinkStyle Style { get; set; } = LinkStyle.Solid;
}
