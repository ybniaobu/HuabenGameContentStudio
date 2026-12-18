namespace YNarrative.Avalonia.Services;

public sealed record BakeIssue(BakeIssueSeverity Severity, string EntityInfo, string Message)
{
    public string SeverityText => Severity.ToDisplayName();
    
    public static BakeIssue Error(string entityInfo, string message) 
        => new(BakeIssueSeverity.Error, entityInfo, message);
    public static BakeIssue Warning(string entityInfo, string message) 
        => new(BakeIssueSeverity.Warning, entityInfo, message);
}