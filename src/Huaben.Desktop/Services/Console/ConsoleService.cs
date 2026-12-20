using System;
using System.Collections.ObjectModel;
using Huaben.Desktop.Models;

namespace Huaben.Desktop.Services;

public sealed class ConsoleService
{
    public ObservableCollection<LogEntry> Entries { get; } = new();
    
    public void Info(string message)
    {
        Add(LogLevel.Info, message);
    }
    
    public void Warning(string message)
    {
        Add(LogLevel.Warning, message);
    }
    
    public void Error(string message)
    {
        Add(LogLevel.Error, message);
    }
    
    public void Clear()
    {
        Entries.Clear();
    }
    
    private void Add(LogLevel level, string message)
    {
        Entries.Add(new LogEntry(DateTimeOffset.Now, level, message));
    }
}