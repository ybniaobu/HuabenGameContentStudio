using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels;

public partial class ConsoleViewModel : ViewModelBase
{
    private readonly ConsoleService _consoleService;
    
    public ConsoleViewModel(ConsoleService consoleService)
    {
        _consoleService = consoleService;
    }
    
    public ObservableCollection<LogEntry> Entries => _consoleService.Entries;
    
    [RelayCommand]
    private void Clear()
    {
        _consoleService.Clear();
    }
}