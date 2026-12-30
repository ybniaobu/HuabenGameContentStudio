using Huaben.Desktop.Models;

namespace Huaben.Desktop.ViewModels.Graph;

/// <summary>
/// 表示图连线的绘制样式。
/// </summary>
public enum GraphEdgeStyle
{
    Solid,
    Dashed,
    Dotted
}

/// <summary>
/// 提供图连线样式转换。
/// </summary>
public static class GraphEdgeStyleExtensions
{
    /// <summary>
    /// 将连线样式转换为图绘制样式。
    /// </summary>
    public static GraphEdgeStyle ToGraphStyle(this LinkStyle value)
    {
        return value switch
        {
            LinkStyle.Solid => GraphEdgeStyle.Solid,
            LinkStyle.Dashed => GraphEdgeStyle.Dashed,
            LinkStyle.Dotted => GraphEdgeStyle.Dotted,
            _ => GraphEdgeStyle.Solid
        };
    }
}
