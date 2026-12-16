using System;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>characters</c> 表中的一条角色记录。
/// </summary>
/// <remarks>
/// 该类型是角色表的领域数据，保存在 ProjectSessionService 的角色数据中。
/// </remarks>
public sealed class CharacterInfo : IKeyedEntity
{
    public long Uid { get; init; }
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Portrait { get; set; } = string.Empty;
    public CharacterType Type { get; set; } = CharacterType.Npc;
    public string Color { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}