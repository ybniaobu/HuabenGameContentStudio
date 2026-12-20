namespace Huaben.Desktop.Models;

public sealed class LocaleInfo : IEntity
{
    public Locale Id { get; set; } = Locale.ZhCn;
    public bool Enabled { get; set; }
}