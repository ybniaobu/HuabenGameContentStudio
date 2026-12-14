namespace YNarrative.Avalonia.Services;

public sealed record BakeIssue(LogLevel Severity, string Entity, string Message)
{
    public string SeverityText => Severity.ToDisplayName();
}