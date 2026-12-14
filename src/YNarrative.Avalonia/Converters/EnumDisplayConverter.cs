using System;
using System.Globalization;
using Avalonia.Data.Converters;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Converters;

public sealed class EnumDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            Status status => status.ToDisplayName(),
            SceneType sceneType => sceneType.ToDisplayName(),
            CharacterType characterType => characterType.ToDisplayName(),
            LineDisplayType displayType => displayType.ToDisplayName(),
            LineFlowType flowType => flowType.ToDisplayName(),
            LinkStyle linkStyle => linkStyle.ToDisplayName(),
            Locale locale => locale.ToDisplayName(),
            OutputFormat outputFormat => outputFormat.ToDisplayName(),
            RuntimeLayout runtimeLayout => runtimeLayout.ToDisplayName(),
            BinaryLayout binaryLayout => binaryLayout.ToDisplayName(),
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}