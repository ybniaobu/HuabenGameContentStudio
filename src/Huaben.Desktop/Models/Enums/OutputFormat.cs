using System;

namespace Huaben.Desktop.Models;

public enum OutputFormat
{
    Json,
    Sqlite,
    Binary
}

public static class OutputFormatExtensions
{
    public static string ToStorageValue(this OutputFormat value)
    {
        return value switch
        {
            OutputFormat.Json => "json",
            OutputFormat.Sqlite => "sqlite",
            OutputFormat.Binary => "binary",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static string ToDisplayName(this OutputFormat value)
    {
        return value switch
        {
            OutputFormat.Json => "JSON",
            OutputFormat.Sqlite => "SQLite",
            OutputFormat.Binary => "Binary",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static OutputFormat Parse(string value)
    {
        return value switch
        {
            "json" => OutputFormat.Json,
            "sqlite" => OutputFormat.Sqlite,
            "binary" => OutputFormat.Binary,
            _ => throw new InvalidOperationException($"无效的 output_format：{value}")
        };
    }
}