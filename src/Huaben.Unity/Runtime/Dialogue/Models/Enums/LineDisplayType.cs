using System;
using System.Text;
using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    [JsonConverter(typeof(LineDisplayTypeJsonConverter))]
    internal enum LineDisplayType
    {
        /// <summary>
        /// 普通
        /// </summary>
        Common,
        
        /// <summary>
        /// 选项
        /// </summary>
        Option,
        
        /// <summary>
        /// 仅演出，无台词
        /// </summary>
        Stage,
        
        /// <summary>
        /// 仅事件，无台词
        /// </summary>
        Event
    }

    internal static class LineDisplayTypeExtensions
    {
        public static string ToStorageValue(this LineDisplayType value)
        {
            return value switch
            {
                LineDisplayType.Common => "common",
                LineDisplayType.Option => "option",
                LineDisplayType.Stage => "stage",
                LineDisplayType.Event => "event",
                _ => string.Empty,
            };
        }
        
        public static LineDisplayType Parse(string raw)
        {
            switch (raw)
            {
                case "common": return LineDisplayType.Common;
                case "option": return LineDisplayType.Option;
                case "stage": return LineDisplayType.Stage;
                case "event": return LineDisplayType.Event;
                default: throw new ArgumentException($"Unknown line display type: {raw}");
            }
        }
        
        public static LineDisplayType Parse(ReadOnlySpan<char> raw)
        {
            if (raw.SequenceEqual("common".AsSpan())) return LineDisplayType.Common;
            if (raw.SequenceEqual("option".AsSpan())) return LineDisplayType.Option;
            if (raw.SequenceEqual("stage".AsSpan())) return LineDisplayType.Stage;
            if (raw.SequenceEqual("event".AsSpan())) return LineDisplayType.Event;
            throw new ArgumentException($"Unknown line display type: {raw.ToString()}");
        }
        
        private static readonly byte[] Common = Encoding.UTF8.GetBytes("common"); // 升级为 7.0 后删除
        private static readonly byte[] Option = Encoding.UTF8.GetBytes("option"); // 升级为 7.0 后删除
        private static readonly byte[] Stage = Encoding.UTF8.GetBytes("stage"); // 升级为 7.0 后删除
        private static readonly byte[] Event = Encoding.UTF8.GetBytes("event"); // 升级为 7.0 后删除
        
        public static LineDisplayType Parse(ReadOnlySpan<byte> raw)
        {
            if (raw.SequenceEqual(Common)) return LineDisplayType.Common; // 升级为 7.0 后，改为 "common"u8
            if (raw.SequenceEqual(Option)) return LineDisplayType.Option; // 升级为 7.0 后，改为 "option"u8
            if (raw.SequenceEqual(Stage)) return LineDisplayType.Stage; // 升级为 7.0 后，改为 "stage"u8
            if (raw.SequenceEqual(Event)) return LineDisplayType.Event; // 升级为 7.0 后，改为 "event"u8
            throw new ArgumentException($"Unknown line display type: {Encoding.UTF8.GetString(raw)}");
        }
    }
}
