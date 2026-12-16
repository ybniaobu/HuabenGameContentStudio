using System;

namespace YNarrative.Avalonia.Services;

public enum BakeIssueSeverity
{
    Warning,
    Error
}

public static class BakeIssueSeverityExtensions
{
    public static string ToDisplayName(this BakeIssueSeverity severity)
    {
        return severity switch
        {
            BakeIssueSeverity.Warning => "警告",
            BakeIssueSeverity.Error => "错误",
            _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, null)
        };
    }
}
