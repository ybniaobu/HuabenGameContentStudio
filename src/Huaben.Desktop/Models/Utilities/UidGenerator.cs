using System;
using System.Threading;

namespace Huaben.Desktop.Models.Utilities;

/// <summary>
/// uid 生成器。
/// </summary>
/// <remarks>
/// uid 用于数据库主键和实体关联，不是策划使用的业务 ID。
/// 仅适用于单进程编辑器。多个进程同时写同一个数据库时，需要额外引入 workerId 或其它唯一性机制。
/// <br/>
/// <br/> 结构：
/// <br/> 45 位毫秒时间戳，大概可使用 1115 年。
/// <br/> 12 位序列号
/// <br/> 共 57 位，始终为正数，且不会等于占位保留值 long.MaxValue。
/// </remarks>
public static class UidGenerator
{
    private const int TimestampBits = 45;
    private const int SequenceBits = 12;

    private const long MaxTimestamp = 1L << TimestampBits;
    private const long SequenceMask = (1L << SequenceBits) - 1;

    private const int TimestampShift = SequenceBits;
    
    private static readonly long Epoch = 
        new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)
            .ToUnixTimeMilliseconds();
    
    private static readonly Lock Gate = new();

    private static long _lastTimestamp = -1;
    private static long _sequence;

    /// <summary>
    /// 生成一个新的 uid。
    /// </summary>
    public static long CreateUid()
    {
        lock (Gate)
        {
            long timestamp = CurrentTimestamp();

            if (timestamp < Epoch)
            {
                throw new InvalidOperationException("系统时间早于雪花 ID 纪元，无法生成 uid。");
            }

            if (timestamp < _lastTimestamp)
            {
                throw new InvalidOperationException($"系统时钟回拨 {_lastTimestamp - timestamp}ms，拒绝生成 uid。");
            }

            if (timestamp == _lastTimestamp)
            {
                if (_sequence >= SequenceMask)
                {
                    throw new InvalidOperationException("当前毫秒的 UID 序列号已用完，无法继续生成。");
                }

                _sequence++;
            }
            else
            {
                _sequence = 0;
            }

            long elapsed = timestamp - Epoch;

            if (elapsed >= MaxTimestamp)
            {
                throw new InvalidOperationException($"雪花 ID 的 {TimestampBits} 位时间戳已溢出。");
            }

            _lastTimestamp = timestamp;

            return (elapsed << TimestampShift) | _sequence;
        }
    }

    private static long CurrentTimestamp()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }
}