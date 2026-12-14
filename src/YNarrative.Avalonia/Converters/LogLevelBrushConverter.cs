using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.Converters;

/// <summary>
/// 将日志级别转换为显示颜色。
/// </summary>
public sealed class LogLevelBrushConverter : IValueConverter
{
    private static readonly IBrush InfoBrush = new SolidColorBrush(Color.Parse("#777777"));
    private static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#F5A623"));
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#D0021B"));
    
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            LogLevel.Info => InfoBrush,
            LogLevel.Warning => WarningBrush,
            LogLevel.Error => ErrorBrush,
            _ => InfoBrush
        };
    }
    
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}