using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Huaben.Desktop.ViewModels.Graph;

/// <summary>
/// 表示图中的一条贝塞尔连线。
/// </summary>
public partial class GraphEdgeViewModel : ObservableObject
{
    private const double ArrowLength = 12;
    private const double ArrowHalfWidth = 6;

    private static readonly IBrush NormalBrush = new SolidColorBrush(Color.Parse("#888888"));
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.Parse("#E8A33D"));

    /// <summary>
    /// 初始化图连线。
    /// </summary>
    public GraphEdgeViewModel(
        GraphNodeViewModel from,
        GraphNodeViewModel to,
        string label,
        object? tag = null,
        GraphEdgeStyle style = GraphEdgeStyle.Solid)
    {
        From = from;
        To = to;
        Label = label;
        Tag = tag;
        Style = style;

        From.PropertyChanged += OnNodePropertyChanged;
        To.PropertyChanged += OnNodePropertyChanged;
    }

    public GraphNodeViewModel From { get; }
    public GraphNodeViewModel To { get; }
    public string Label { get; }
    public object? Tag { get; }
    public GraphEdgeStyle Style { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stroke))]
    [NotifyPropertyChangedFor(nameof(StrokeThickness))]
    public partial bool IsSelected { get; set; }

    public IBrush Stroke => IsSelected ? SelectedBrush : NormalBrush;

    public double StrokeThickness => IsSelected ? 3 : 1.5;

    /// <summary>
    /// 获取连线虚线样式。
    /// </summary>
    public AvaloniaList<double>? StrokeDashArray => Style switch
    {
        GraphEdgeStyle.Dashed => [7, 5],
        GraphEdgeStyle.Dotted => [1, 4],
        _ => null
    };

    public double X1 => BuildCurve().Start.X;

    public double Y1 => BuildCurve().Start.Y;

    public double X2 => BuildCurve().End.X;

    public double Y2 => BuildCurve().End.Y;

    public Point StartPoint => BuildCurve().Start;

    public Point EndPoint => BuildCurve().End;

    /// <summary>
    /// 获取连线路径。
    /// </summary>
    public Geometry Geometry
    {
        get
        {
            Curve curve = BuildCurve();
            StreamGeometry geometry = new();

            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(curve.Start, false);
                context.CubicBezierTo(curve.Control1, curve.Control2, curve.End);
            }

            return geometry;
        }
    }

    /// <summary>
    /// 获取箭头路径。
    /// </summary>
    public Geometry ArrowGeometry
    {
        get
        {
            Curve curve = BuildCurve();
            double dx = curve.End.X - curve.Control2.X;
            double dy = curve.End.Y - curve.Control2.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);

            if (length < 0.001)
            {
                dx = curve.End.X - curve.Start.X;
                dy = curve.End.Y - curve.Start.Y;
                length = Math.Sqrt(dx * dx + dy * dy);
            }

            if (length < 0.001)
            {
                return new StreamGeometry();
            }

            double ux = dx / length;
            double uy = dy / length;
            double px = -uy;
            double py = ux;

            Point basePoint = new(
                curve.End.X - ux * ArrowLength,
                curve.End.Y - uy * ArrowLength);
            Point left = new(
                basePoint.X + px * ArrowHalfWidth,
                basePoint.Y + py * ArrowHalfWidth);
            Point right = new(
                basePoint.X - px * ArrowHalfWidth,
                basePoint.Y - py * ArrowHalfWidth);

            StreamGeometry geometry = new();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(curve.End, true);
                context.LineTo(left);
                context.LineTo(right);
                context.EndFigure(true);
            }

            return geometry;
        }
    }

    private void OnNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(GraphNodeViewModel.X) or nameof(GraphNodeViewModel.Y)))
        {
            return;
        }

        OnPropertyChanged(nameof(X1));
        OnPropertyChanged(nameof(Y1));
        OnPropertyChanged(nameof(X2));
        OnPropertyChanged(nameof(Y2));
        OnPropertyChanged(nameof(StartPoint));
        OnPropertyChanged(nameof(EndPoint));
        OnPropertyChanged(nameof(Geometry));
        OnPropertyChanged(nameof(ArrowGeometry));
    }

    private Curve BuildCurve()
    {
        double dx = To.X - From.X;
        double dy = To.Y - From.Y;

        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            double startX = dx >= 0 ? From.X + From.Width : From.X;
            double endX = dx >= 0 ? To.X : To.X + To.Width;
            double startY = From.Y + From.Height / 2;
            double endY = To.Y + To.Height / 2;
            double offset = Math.Max(60, Math.Abs(endX - startX) * 0.5);
            double direction = dx >= 0 ? 1 : -1;

            return new Curve(
                new Point(startX, startY),
                new Point(startX + direction * offset, startY),
                new Point(endX - direction * offset, endY),
                new Point(endX, endY));
        }
        else
        {
            double startX = From.X + From.Width / 2;
            double endX = To.X + To.Width / 2;
            double startY = dy >= 0 ? From.Y + From.Height : From.Y;
            double endY = dy >= 0 ? To.Y : To.Y + To.Height;
            double offset = Math.Max(60, Math.Abs(endY - startY) * 0.5);
            double direction = dy >= 0 ? 1 : -1;

            return new Curve(
                new Point(startX, startY),
                new Point(startX, startY + direction * offset),
                new Point(endX, endY - direction * offset),
                new Point(endX, endY));
        }
    }

    private readonly record struct Curve(
        Point Start,
        Point Control1,
        Point Control2,
        Point End);
}
