using System;
using System.Text;
using System.Text.Json.Serialization;
using UnityEngine;

namespace Huaben.Unity
{
    [JsonConverter(typeof(LocaleJsonConverter))]
    public enum Locale
    {
        [InspectorName("Simplified Chinese")] ZhCn,
        [InspectorName("Traditional Chinese")] ZhTw,
        [InspectorName("English")] EnUs,
        [InspectorName("Japanese")] JaJp,
        [InspectorName("Korean")] KoKr
    }

    public static class LocaleExtensions
    {
        public static string ToStorageValue(this Locale value)
        {
            return value switch
            {
                Locale.ZhCn => "zh_cn",
                Locale.ZhTw => "zh_tw",
                Locale.EnUs => "en_us",
                Locale.JaJp => "ja_jp",
                Locale.KoKr => "ko_kr",
                _ => string.Empty,
            };
        }

        public static Locale Parse(string raw)
        {
            switch (raw)
            {
                case "zh_cn": return Locale.ZhCn;
                case "zh_tw": return Locale.ZhTw;
                case "en_us": return Locale.EnUs;
                case "ja_jp": return Locale.JaJp;
                case "ko_kr": return Locale.KoKr;
                default: throw new ArgumentException($"Unknown locale: {raw}");
            }
        }
        
        public static Locale Parse(ReadOnlySpan<char> raw)
        {
            if (raw.SequenceEqual("zh_cn".AsSpan())) return Locale.ZhCn;
            if (raw.SequenceEqual("zh_tw".AsSpan())) return Locale.ZhTw;
            if (raw.SequenceEqual("en_us".AsSpan())) return Locale.EnUs;
            if (raw.SequenceEqual("ja_jp".AsSpan())) return Locale.JaJp;
            if (raw.SequenceEqual("ko_kr".AsSpan())) return Locale.KoKr;
            throw new ArgumentException($"Unknown locale: {raw.ToString()}");
        }
        
        private static readonly byte[] ZhCn = Encoding.UTF8.GetBytes("zh_cn"); // 升级为 7.0 后删除
        private static readonly byte[] ZhTw = Encoding.UTF8.GetBytes("zh_tw"); // 升级为 7.0 后删除
        private static readonly byte[] EnUs = Encoding.UTF8.GetBytes("en_us"); // 升级为 7.0 后删除
        private static readonly byte[] JaJp = Encoding.UTF8.GetBytes("ja_jp"); // 升级为 7.0 后删除
        private static readonly byte[] KoKr = Encoding.UTF8.GetBytes("ko_kr"); // 升级为 7.0 后删除
        
        public static Locale Parse(ReadOnlySpan<byte> raw)
        {
            if (raw.SequenceEqual(ZhCn)) return Locale.ZhCn; // 升级为 7.0 后，改为 "zh_cn"u8
            if (raw.SequenceEqual(ZhTw)) return Locale.ZhTw; // 升级为 7.0 后，改为 "zh_tw"u8
            if (raw.SequenceEqual(EnUs)) return Locale.EnUs; // 升级为 7.0 后，改为 "en_us"u8
            if (raw.SequenceEqual(JaJp)) return Locale.JaJp; // 升级为 7.0 后，改为 "ja_jp"u8
            if (raw.SequenceEqual(KoKr)) return Locale.KoKr; // 升级为 7.0 后，改为 "ko_kr"u8
            throw new ArgumentException($"Unknown locale: {Encoding.UTF8.GetString(raw)}");
        }
    }
}
