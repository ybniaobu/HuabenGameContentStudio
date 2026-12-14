using System;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 表示控制台输出的一条记录。
/// </summary>
/// <param name="Time">记录的时间戳。</param>
/// <param name="Level">日志级别。</param>
/// <param name="Message">日志消息。</param>
public sealed record LogEntry(DateTimeOffset Time, LogLevel Level, string Message)
{
    public string LevelText => Level.ToDisplayName();
}