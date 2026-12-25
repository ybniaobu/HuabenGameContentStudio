using System;
using System.Text;

namespace Huaben.Unity.Dialogue.Models
{
    public enum CharacterType
    {
        /// <summary>
        /// 玩家
        /// </summary>
        Player,
        
        /// <summary>
        /// 主角
        /// </summary>
        Main,
        
        /// <summary>
        /// 配角
        /// </summary>
        Supporting,
        
        /// <summary>
        /// 非玩家角色
        /// </summary>
        Npc,
        
        /// <summary>
        /// 群演
        /// </summary>
        Extra,
        
        /// <summary>
        /// 旁白
        /// </summary>
        Narrator,
        
        /// <summary>
        /// 系统
        /// </summary>
        System
    }

    internal static class CharacterTypeExtensions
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
                _ => string.Empty,
            };
        }
        
        public static CharacterType Parse(string raw)
        {
            switch (raw)
            {
                case "player": return CharacterType.Player;
                case "main": return CharacterType.Main;
                case "supporting": return CharacterType.Supporting;
                case "npc": return CharacterType.Npc;
                case "extra": return CharacterType.Extra;
                case "narrator": return CharacterType.Narrator;
                case "system": return CharacterType.System;
                default: throw new ArgumentException($"Unknown character type: {raw}");
            }
        }
        
        public static CharacterType Parse(ReadOnlySpan<char> raw)
        {
            if (raw.SequenceEqual("player".AsSpan())) return CharacterType.Player;
            if (raw.SequenceEqual("main".AsSpan())) return CharacterType.Main;
            if (raw.SequenceEqual("supporting".AsSpan())) return CharacterType.Supporting;
            if (raw.SequenceEqual("npc".AsSpan())) return CharacterType.Npc;
            if (raw.SequenceEqual("extra".AsSpan())) return CharacterType.Extra;
            if (raw.SequenceEqual("narrator".AsSpan())) return CharacterType.Narrator;
            if (raw.SequenceEqual("system".AsSpan())) return CharacterType.System;
            throw new ArgumentException($"Unknown character type: {raw.ToString()}");
        }
        
        private static readonly byte[] Player = Encoding.UTF8.GetBytes("player"); // 升级为 7.0 后删除
        private static readonly byte[] Main = Encoding.UTF8.GetBytes("main"); // 升级为 7.0 后删除
        private static readonly byte[] Supporting = Encoding.UTF8.GetBytes("supporting"); // 升级为 7.0 后删除
        private static readonly byte[] Npc = Encoding.UTF8.GetBytes("npc"); // 升级为 7.0 后删除
        private static readonly byte[] Extra = Encoding.UTF8.GetBytes("extra"); // 升级为 7.0 后删除
        private static readonly byte[] Narrator = Encoding.UTF8.GetBytes("narrator"); // 升级为 7.0 后删除
        private static readonly byte[] System = Encoding.UTF8.GetBytes("system"); // 升级为 7.0 后删除
        
        public static CharacterType Parse(ReadOnlySpan<byte> raw)
        {
            if (raw.SequenceEqual(Player)) return CharacterType.Player; // 升级为 7.0 后，改为 "player"u8
            if (raw.SequenceEqual(Main)) return CharacterType.Main; // 升级为 7.0 后，改为 "main"u8
            if (raw.SequenceEqual(Supporting)) return CharacterType.Supporting; // 升级为 7.0 后，改为 "supporting"u8
            if (raw.SequenceEqual(Npc)) return CharacterType.Npc; // 升级为 7.0 后，改为 "npc"u8
            if (raw.SequenceEqual(Extra)) return CharacterType.Extra; // 升级为 7.0 后，改为 "extra"u8
            if (raw.SequenceEqual(Narrator)) return CharacterType.Narrator; // 升级为 7.0 后，改为 "narrator"u8
            if (raw.SequenceEqual(System)) return CharacterType.System; // 升级为 7.0 后，改为 "system"u8
            throw new ArgumentException($"Unknown character type: {Encoding.UTF8.GetString(raw)}");
        }
    }
}
