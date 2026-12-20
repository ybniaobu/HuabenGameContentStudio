using System;

namespace Huaben.Desktop.Models;

/// <summary>
/// 表示节点图的连线绘制样式。
/// </summary>
public enum LinkStyle
{
    Solid,
    Dashed,
    Dotted
}

public static class LinkStyleExtensions
{
    public static string ToStorageValue(this LinkStyle value)
    {
        return value switch
        {
            LinkStyle.Solid => "solid",
            LinkStyle.Dashed => "dashed",
            LinkStyle.Dotted => "dotted",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this LinkStyle value)
    {
        return value switch
        {
            LinkStyle.Solid => "实线",
            LinkStyle.Dashed => "虚线",
            LinkStyle.Dotted => "点线",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static LinkStyle Parse(string value)
    {
        return value switch
        {
            "solid" => LinkStyle.Solid,
            "dashed" => LinkStyle.Dashed,
            "dotted" => LinkStyle.Dotted,
            _ => throw new InvalidOperationException($"无效的连线样式：{value}")
        };
    }
}