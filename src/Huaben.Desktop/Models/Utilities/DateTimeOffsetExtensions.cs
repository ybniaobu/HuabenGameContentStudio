using System;
using System.Globalization;

namespace Huaben.Desktop.Models.Utilities;

/// <summary>
/// 提供 <see cref="DateTimeOffset"/> 的存储和显示转换。
/// </summary>
public static class DateTimeOffsetExtensions
{
    /// <summary>
    /// 转换为数据库存储文本，保留时区偏移，可完整往返。
    /// </summary>
    /// <param name="dateTimeOffset">日期时间。</param>
    /// <returns>ISO 8601 往返格式文本。</returns>
    public static string ToStorageValue(this DateTimeOffset dateTimeOffset)
    {
        return dateTimeOffset.ToString("o", CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// 转换为界面显示文本。
    /// </summary>
    /// <param name="dateTimeOffset">日期时间。</param>
    /// <returns>本地时间，格式为 yyyy-MM-dd HH:mm:ss。</returns>
    public static string ToDisplayText(this DateTimeOffset dateTimeOffset)
    {
        return dateTimeOffset
            .ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// 将数据库存储文本解析为 <see cref="DateTimeOffset"/>。
    /// </summary>
    /// <param name="storageValue">数据库存储文本。</param>
    /// <returns><see cref="DateTimeOffset"/> 实例。</returns>
    public static DateTimeOffset Parse(string storageValue)
    {
        return DateTimeOffset.ParseExact(storageValue, "o", CultureInfo.InvariantCulture);
    }
}