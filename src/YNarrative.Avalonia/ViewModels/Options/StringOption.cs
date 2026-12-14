namespace YNarrative.Avalonia.ViewModels;

/// <summary>
/// 表示一个以业务键标识的字符串选项。
/// </summary>
/// <param name="Id">业务键 ID。</param>
/// <param name="DisplayName">界面显示名称。</param>
public sealed record StringOption(string Id, string DisplayName);

public static class OptionIds
{
    /// <summary>
    /// 表示所有的特殊业务键 ID。
    /// </summary>
    public const string All = "__all__";
    
    /// <summary>
    /// 表示未归档的特殊业务键 ID。
    /// </summary>
    public const string Unassigned = "__unassigned__";
}
