using System;
using System.Text;
using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    [JsonConverter(typeof(LineFlowTypeJsonConverter))]
    internal enum LineFlowType
    {
        /// <summary>
        /// 下一句
        /// </summary>
        Next,
        
        /// <summary>
        /// 分支选项选择
        /// </summary>
        Choice,
        
        /// <summary>
        /// 随机选择
        /// </summary>
        Random,
        
        /// <summary>
        /// 场景结束
        /// </summary>
        End
    }
    
    internal static class LineFlowTypeExtensions
    {
        public static string ToStorageValue(this LineFlowType value)
        {
            return value switch
            {
                LineFlowType.Next => "next",
                LineFlowType.Choice => "choice",
                LineFlowType.Random => "random",
                LineFlowType.End => "end",
                _ => string.Empty,
            };
        }
        
        public static LineFlowType Parse(string raw)
        {
            switch (raw)
            {
                case "next": return LineFlowType.Next;
                case "choice": return LineFlowType.Choice;
                case "random": return LineFlowType.Random;
                case "end": return LineFlowType.End;
                default: throw new ArgumentException($"Unknown line flow type: {raw}");
            }
        }
        
        public static LineFlowType Parse(ReadOnlySpan<char> raw)
        {
            if (raw.SequenceEqual("next".AsSpan())) return LineFlowType.Next;
            if (raw.SequenceEqual("choice".AsSpan())) return LineFlowType.Choice;
            if (raw.SequenceEqual("random".AsSpan())) return LineFlowType.Random;
            if (raw.SequenceEqual("end".AsSpan())) return LineFlowType.End;
            throw new ArgumentException($"Unknown line flow type: {raw.ToString()}");
        }
        
        private static readonly byte[] Next = Encoding.UTF8.GetBytes("next"); // 升级为 7.0 后删除
        private static readonly byte[] Choice = Encoding.UTF8.GetBytes("choice"); // 升级为 7.0 后删除
        private static readonly byte[] Random = Encoding.UTF8.GetBytes("random"); // 升级为 7.0 后删除
        private static readonly byte[] End = Encoding.UTF8.GetBytes("end"); // 升级为 7.0 后删除
        
        public static LineFlowType Parse(ReadOnlySpan<byte> raw)
        {
            if (raw.SequenceEqual(Next)) return LineFlowType.Next; // 升级为 7.0 后，改为 "next"u8
            if (raw.SequenceEqual(Choice)) return LineFlowType.Choice; // 升级为 7.0 后，改为 "choice"u8
            if (raw.SequenceEqual(Random)) return LineFlowType.Random; // 升级为 7.0 后，改为 "random"u8
            if (raw.SequenceEqual(End)) return LineFlowType.End; // 升级为 7.0 后，改为 "end"u8
            throw new ArgumentException($"Unknown line flow type: {Encoding.UTF8.GetString(raw)}");
        }
    }
}
