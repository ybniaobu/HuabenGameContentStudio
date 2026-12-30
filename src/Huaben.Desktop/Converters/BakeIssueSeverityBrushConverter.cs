using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Huaben.Desktop.Services;

namespace Huaben.Desktop.Converters;

public sealed class BakeIssueSeverityBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            BakeIssueSeverity.Warning => Brushes.DarkOrange,
            BakeIssueSeverity.Error => Brushes.DarkRed,
            _ => Brushes.White
        };
    }
    
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}