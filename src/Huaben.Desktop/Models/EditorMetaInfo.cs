using System;

namespace Huaben.Desktop.Models;

/// <summary>
/// 表示编辑器的元信息。
/// </summary>
/// <remarks>
/// 目前仅包含编辑器版本号。
/// </remarks>
public sealed class EditorMetaInfo : IEntity
{
    public string EditorVersion { get; set; } = "0.0.0";
}