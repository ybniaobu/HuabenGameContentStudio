using System;

namespace Huaben.Desktop.Models;

public enum BinaryLayout
{
    EdgeSet,
    Csr
}

public static class BinaryLayoutExtensions
{
    public static string ToStorageValue(this BinaryLayout value)
    {
        return value switch
        {
            BinaryLayout.EdgeSet => "edge_set",
            BinaryLayout.Csr => "csr",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static string ToDisplayName(this BinaryLayout value)
    {
        return value switch
        {
            BinaryLayout.EdgeSet => "边集数组",
            BinaryLayout.Csr => "压缩稀疏行",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }

    public static BinaryLayout Parse(string value)
    {
        return value switch
        {
            "edge_set" => BinaryLayout.EdgeSet,
            "csr" => BinaryLayout.Csr,
            _ => throw new InvalidOperationException($"无效的 binary_layout：{value}")
        };
    }
}