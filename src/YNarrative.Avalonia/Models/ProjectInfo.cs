using System;
using System.Collections.Generic;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表示 <c>project</c> 表中的一条项目记录。
/// </summary>
/// <remarks>
/// 该类型是项目表的领域数据，保存在 ProjectSessionService 的项目数据中。
/// </remarks>
public sealed class ProjectInfo : IEntity
{
    public string Name { get; set; } = "未命名项目";
    public string Author { get; set; } = "未知作者";
    public string Version { get; set; } = "0.0.0";
    public Locale DefaultLocale { get; set; } = Locale.ZhCn;
    public Locale FallbackLocale { get; set; } = Locale.EnUs;
    public OutputFormat OutputFormat { get; set; } = OutputFormat.Json;
    public RuntimeLayout RuntimeLayout { get; set; } = RuntimeLayout.Adjacency;
    public BinaryLayout BinaryLayout { get; set; } = BinaryLayout.EdgeSet;
    public string Description { get; set; } = "暂无描述";
    public string Note { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}