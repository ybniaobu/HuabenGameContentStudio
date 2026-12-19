using System;

namespace YNarrative.Avalonia.Models;

public enum Locale
{
    ZhCn,
    ZhTw,
    EnUs,
    JaJp,
    KoKr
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
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this Locale value)
    {
        return value switch
        {
            Locale.ZhCn => "简体中文",
            Locale.ZhTw => "繁体中文",
            Locale.EnUs => "英语",
            Locale.JaJp => "日语",
            Locale.KoKr => "韩语",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static Locale Parse(string value)
    {
        return value switch
        {
            "zh_cn" => Locale.ZhCn,
            "zh_tw" => Locale.ZhTw,
            "en_us" => Locale.EnUs,
            "ja_jp" => Locale.JaJp,
            "ko_kr" => Locale.KoKr,
            _ => throw new InvalidOperationException($"无效的 default_locale：{value}")
        };
    }
}