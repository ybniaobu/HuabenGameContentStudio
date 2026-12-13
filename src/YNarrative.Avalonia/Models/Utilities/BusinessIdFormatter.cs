using System;

namespace YNarrative.Avalonia.Models.Utilities;

/// <summary>
/// 根据业务 ID 生成显示名称。
/// </summary>
public static class BusinessIdFormatter
{
    private static readonly string[] ChineseDigits =
    [
        "零", "一", "二", "三", "四", "五", "六", "七", "八", "九"
    ];
    
    public static string GetChapterName(ReadOnlySpan<char> id)
    {
        if (int.TryParse(id.Slice(2), out int number) && number >= 0)
        {
            return $"第{ToChineseNumber(number)}章";
        }

        throw new ArgumentException($"Invalid business ID format: {id}", nameof(id));
    }
    
    public static string GetSceneName(ReadOnlySpan<char> id)
    {
        if (int.TryParse(id.Slice(6), out int number) && number >= 0)
        {
            return $"场景{ToChineseNumber(number)}";
        }

        throw new ArgumentException($"Invalid business ID format: {id}", nameof(id));
    }
    
    private static string ToChineseNumber(int number)
    {
        switch (number)
        {
            case < 10:
                return ChineseDigits[number];
            case < 20:
                return number == 10 ? "十" : $"十{ChineseDigits[number % 10]}";
            case < 100:
                int tens = number / 10;
                int ones = number % 10;
                return ones == 0
                    ? $"{ChineseDigits[tens]}十"
                    : $"{ChineseDigits[tens]}十{ChineseDigits[ones]}";
            case < 1000:
                int hundreds = number / 100;
                int remainder = number % 100;
                return remainder == 0
                    ? $"{ChineseDigits[hundreds]}百"
                    : $"{ChineseDigits[hundreds]}百{ToChineseNumber(remainder)}";
            default: 
                throw new ArgumentOutOfRangeException(nameof(number), "Number must be non-negative and less than 1000.");
        }
    }
}