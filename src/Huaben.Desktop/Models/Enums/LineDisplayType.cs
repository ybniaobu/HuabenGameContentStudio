using System;

namespace Huaben.Desktop.Models;

/// <summary>
/// 台词节点的显示类型，决定了台词的显示方式和交互方式。
/// </summary>
public enum LineDisplayType
{
    Common, // 普通台词
    Option, // 选项
    Stage, // 仅演出，无台词
    Event, // 事件
    Comment // 编辑器注释，不导出
}

public static class LineDisplayTypeExtensions
{
    public static string ToStorageValue(this LineDisplayType value)
    {
        return value switch
        {
            LineDisplayType.Common => "common",
            LineDisplayType.Option => "option",
            LineDisplayType.Stage => "stage",
            LineDisplayType.Event => "event",
            LineDisplayType.Comment => "comment",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this LineDisplayType value)
    {
        return value switch
        {
            LineDisplayType.Common => "普通",
            LineDisplayType.Option => "选项",
            LineDisplayType.Stage => "演出",
            LineDisplayType.Event => "事件",
            LineDisplayType.Comment => "注释",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static LineDisplayType Parse(string value)
    {
        return value switch
        {
            "common" => LineDisplayType.Common,
            "option" => LineDisplayType.Option,
            "stage" => LineDisplayType.Stage,
            "event" => LineDisplayType.Event,
            "comment" => LineDisplayType.Comment,
            _ => throw new InvalidOperationException($"无效的台词显示类型：{value}")
        };
    }
}