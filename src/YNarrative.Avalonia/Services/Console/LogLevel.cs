using System;

namespace YNarrative.Avalonia.Services;

public enum LogLevel
{
    Info,
    Warning,
    Error
}

public static class LogLevelExtensions
{
    public static string ToDisplayName(this LogLevel level)
    {
        return level switch
        {
            LogLevel.Info => "INFO",
            LogLevel.Warning => "WARNING",
            LogLevel.Error => "ERROR",
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
    }
}