namespace YNarrative.Avalonia.Services;

public sealed record BakeIssue(BakeIssueSeverity Severity, string Entity, string Message)
{
    public string SeverityText => Severity.ToDisplayName();
}