using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Huaben.Desktop.ViewModels;
using Huaben.Desktop.ViewModels.Graph;

namespace Huaben.Desktop.Views;

/// <summary>
/// 场景图视图。
/// </summary>
public partial class SceneGraphView : UserControl
{
    private GraphNodeViewModel? _draggedNode;
    private Point _dragStart;
    private float _nodeStartX;
    private float _nodeStartY;
    private bool _isPanning;
    private Point _panStart;
    private Vector _panOffsetStart;

    /// <summary>
    /// 初始化场景图视图。
    /// </summary>
    public SceneGraphView()
    {
        InitializeComponent();

        GraphScrollViewer.AddHandler(
            InputElement.PointerPressedEvent,
            OnBackgroundPointerPressed,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        GraphScrollViewer.AddHandler(
            InputElement.PointerMovedEvent,
            OnBackgroundPointerMoved,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        GraphScrollViewer.AddHandler(
            InputElement.PointerReleasedEvent,
            OnBackgroundPointerReleased,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
    }

    /// <summary>
    /// 处理图连线点击。
    /// </summary>
    private void OnEdgePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: GraphEdgeViewModel edge } &&
            DataContext is SceneGraphViewModel viewModel)
        {
            viewModel.SelectEdge(edge);
            e.Handled = true;
        }
    }

    /// <summary>
    /// 开始拖动背景平移节点图。
    /// </summary>
    private void OnBackgroundPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_isPanning ||
            e.Source is ScrollBar ||
            e.Source is Control { DataContext: GraphNodeViewModel or GraphEdgeViewModel } ||
            !e.GetCurrentPoint(GraphScrollViewer).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isPanning = true;
        _panStart = e.GetPosition(GraphScrollViewer);
        _panOffsetStart = GraphScrollViewer.Offset;
        e.Pointer.Capture(GraphScrollViewer);
        e.Handled = true;
    }

    /// <summary>
    /// 拖动背景平移节点图。
    /// </summary>
    private void OnBackgroundPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isPanning)
        {
            return;
        }

        Point position = e.GetPosition(GraphScrollViewer);
        double maxX = Math.Max(0, GraphScrollViewer.Extent.Width - GraphScrollViewer.Viewport.Width);
        double maxY = Math.Max(0, GraphScrollViewer.Extent.Height - GraphScrollViewer.Viewport.Height);
        double x = Math.Clamp(_panOffsetStart.X - (position.X - _panStart.X), 0, maxX);
        double y = Math.Clamp(_panOffsetStart.Y - (position.Y - _panStart.Y), 0, maxY);

        GraphScrollViewer.Offset = new Vector(x, y);
        e.Handled = true;
    }

    /// <summary>
    /// 结束背景拖动。
    /// </summary>
    private void OnBackgroundPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isPanning)
        {
            return;
        }

        _isPanning = false;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    /// <summary>
    /// 开始拖动场景节点。
    /// </summary>
    private void OnNodePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control ||
            control.DataContext is not GraphNodeViewModel node ||
            !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (DataContext is SceneGraphViewModel viewModel)
        {
            viewModel.SelectedNode = node;
        }

        _draggedNode = node;
        _dragStart = e.GetPosition(GraphCanvas);
        _nodeStartX = node.X;
        _nodeStartY = node.Y;
        e.Pointer.Capture(control);
    }

    /// <summary>
    /// 拖动场景节点。
    /// </summary>
    private void OnNodePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_draggedNode is null)
        {
            return;
        }

        Point position = e.GetPosition(GraphCanvas);
        _draggedNode.X = Math.Max(0, _nodeStartX + (float) (position.X - _dragStart.X));
        _draggedNode.Y = Math.Max(0, _nodeStartY + (float) (position.Y - _dragStart.Y));

        if (DataContext is SceneGraphViewModel viewModel)
        {
            viewModel.GraphWidth = Math.Max(viewModel.GraphWidth, _draggedNode.X + 240);
            viewModel.GraphHeight = Math.Max(viewModel.GraphHeight, _draggedNode.Y + 160);
        }
    }

    /// <summary>
    /// 结束拖动并保存场景节点位置。
    /// </summary>
    private void OnNodePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_draggedNode is null)
        {
            return;
        }

        GraphNodeViewModel node = _draggedNode;
        _draggedNode = null;
        e.Pointer.Capture(null);

        if (DataContext is SceneGraphViewModel viewModel)
        {
            viewModel.CommitNodePosition(node);
        }
    }
}
