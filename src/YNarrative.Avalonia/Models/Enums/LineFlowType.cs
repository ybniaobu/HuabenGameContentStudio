using System;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 台词节点后续走向的类型，决定了台词后续的行为。
/// </summary>
public enum LineFlowType
{
    Next, // 继续下一句
    Choice, // 分支选择
    Random, // 随机分支
    End, // 场景结束
    Comment // 注释
}

public static class LineFlowTypeExtensions
{
    public static string ToStorageValue(this LineFlowType value)
    {
        return value switch
        {
            LineFlowType.Next => "next",
            LineFlowType.Choice => "choice",
            LineFlowType.Random => "random",
            LineFlowType.End => "end",
            LineFlowType.Comment => "comment",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this LineFlowType value)
    {
        return value switch
        {
            LineFlowType.Next => "下一句",
            LineFlowType.Choice => "选择",
            LineFlowType.Random => "随机",
            LineFlowType.End => "结束",
            LineFlowType.Comment => "注释",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static LineFlowType Parse(string value)
    {
        return value switch
        {
            "next" => LineFlowType.Next,
            "choice" => LineFlowType.Choice,
            "random" => LineFlowType.Random,
            "end" => LineFlowType.End,
            "comment" => LineFlowType.Comment,
            _ => throw new InvalidOperationException($"无效的台词流向类型：{value}")
        };
    }
}
