using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace YNarrative.Avalonia.Converters;

public sealed class OctalColorCodeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string text = value as string ?? string.Empty;
        
        return Color.TryParse(text, out Color color) ? color : Colors.White;
    }
    
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is Color color ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : string.Empty;
    }
}