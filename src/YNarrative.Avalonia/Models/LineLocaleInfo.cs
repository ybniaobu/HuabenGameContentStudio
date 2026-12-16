namespace YNarrative.Avalonia.Models;

public sealed class LineLocaleInfo : IEntity
{
    public long LineUid { get; set; }
    public string LineId { get; set; } = string.Empty;
    public Locale LocaleId { get; set; } = Locale.ZhCn;
    public string Content { get; set; } = string.Empty;
}