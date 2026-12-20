using CommunityToolkit.Mvvm.ComponentModel;

namespace Huaben.Desktop.ViewModels.Graph;

/// <summary>
/// 表示图中的一个节点。
/// </summary>
public partial class GraphNodeViewModel : ObservableObject
{
    /// <summary>
    /// 获取节点唯一键。
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// 获取节点标题。
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// 获取节点副标题。
    /// </summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>
    /// 获取或设置节点横坐标。
    /// </summary>
    [ObservableProperty]
    public partial float X { get; set; }

    /// <summary>
    /// 获取或设置节点纵坐标。
    /// </summary>
    [ObservableProperty]
    public partial float Y { get; set; }

    /// <summary>
    /// 获取节点宽度。
    /// </summary>
    public float Width { get; init; } = 160;

    /// <summary>
    /// 获取节点高度。
    /// </summary>
    public float Height { get; init; } = 64;

    /// <summary>
    /// 获取节点颜色。
    /// </summary>
    public string Color { get; init; } = "#FFFFFF";

    /// <summary>
    /// 获取原始业务对象。
    /// </summary>
    public object? Tag { get; init; }
}
