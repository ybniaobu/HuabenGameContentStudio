using System;

namespace YNarrative.Avalonia.ViewModels;

/// <summary>
/// 表示枚举类型的选项。用于 ComboBox 等控件的绑定。
/// </summary>
/// <param name="Value">枚举值。</param>
/// <param name="DisplayName">显示名称。</param>
/// <typeparam name="T">枚举类型。</typeparam>
public sealed record EnumOption<T>(T Value, string DisplayName) where T : struct, Enum;