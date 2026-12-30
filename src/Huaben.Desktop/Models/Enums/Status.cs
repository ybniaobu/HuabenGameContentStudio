using System;

namespace Huaben.Desktop.Models;

public enum Status
{
    Draft,
    Review,
    Pending,
    Done
}

public static class StatusExtensions
{
    public static string ToStorageValue(this Status value)
    {
        return value switch
        {
            Status.Draft => "draft",
            Status.Review => "review",
            Status.Pending => "pending",
            Status.Done => "done",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this Status value)
    {
        return value switch
        {
            Status.Draft => "草稿",
            Status.Review => "校对",
            Status.Pending => "待定",
            Status.Done => "完成",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static Status Parse(string value)
    {
        return value switch
        {
            "draft" => Status.Draft,
            "review" => Status.Review,
            "pending" => Status.Pending,
            "done" => Status.Done,
            _ => throw new InvalidOperationException($"无效的章节状态：{value}")
        };
    }
}