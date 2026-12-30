using System;

namespace Huaben.Desktop.Models;

public enum CharacterType
{
    Player,
    Main,
    Supporting,
    Npc,
    Extra,
    Narrator,
    System
}

public static class CharacterTypeExtensions
{
    public static string ToStorageValue(this CharacterType value)
    {
        return value switch
        {
            CharacterType.Player => "player",
            CharacterType.Main => "main",
            CharacterType.Supporting => "supporting",
            CharacterType.Npc => "npc",
            CharacterType.Extra => "extra",
            CharacterType.Narrator => "narrator",
            CharacterType.System => "system",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this CharacterType value)
    {
        return value switch
        {
            CharacterType.Player => "玩家",
            CharacterType.Main => "主角",
            CharacterType.Supporting => "配角",
            CharacterType.Npc => "NPC",
            CharacterType.Extra => "路人",
            CharacterType.Narrator => "旁白",
            CharacterType.System => "系统",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static CharacterType Parse(string value)
    {
        return value switch
        {
            "player" => CharacterType.Player,
            "main" => CharacterType.Main,
            "supporting" => CharacterType.Supporting,
            "npc" => CharacterType.Npc,
            "extra" => CharacterType.Extra,
            "narrator" => CharacterType.Narrator,
            "system" => CharacterType.System,
            _ => throw new InvalidOperationException($"无效的角色类型：{value}")
        };
    }
}
