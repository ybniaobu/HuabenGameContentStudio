using System;

namespace Huaben.Desktop.Models;

public enum RuntimeLayout
{
    Adjacency,
    Csr
}

public static class RuntimeLayoutExtensions
{
    public static string ToStorageValue(this RuntimeLayout value)
    {
        return value switch
        {
            RuntimeLayout.Adjacency => "adjacency",
            RuntimeLayout.Csr => "csr",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static string ToDisplayName(this RuntimeLayout value)
    {
        return value switch
        {
            RuntimeLayout.Adjacency => "邻接表",
            RuntimeLayout.Csr => "压缩稀疏行",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static RuntimeLayout Parse(string value)
    {
        return value switch
        {
            "adjacency" => RuntimeLayout.Adjacency,
            "csr" => RuntimeLayout.Csr,
            _ => throw new InvalidOperationException($"无效的 runtime_layout：{value}")
        };
    }
}