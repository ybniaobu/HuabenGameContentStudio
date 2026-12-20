using Microsoft.Data.Sqlite;

namespace Huaben.Desktop.Data.Utilities;

public static class SqliteDataReaderExtensions
{
    /// <summary>
    /// 从 <see cref="SqliteDataReader"/> 中获取指定列的 <see cref="long"/> 值，如果该列为 NULL，则返回 null。
    /// </summary>
    /// <param name="reader">要从中获取值的 <see cref="SqliteDataReader"/> 实例。</param>
    /// <param name="ordinal">要获取值的列的索引。</param>
    /// <returns>指定列的 <see cref="long"/> 值，如果该列为 NULL，则返回 null。</returns>
    public static long? GetInt64OrNull(this SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }
}