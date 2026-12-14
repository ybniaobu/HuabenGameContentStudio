using CommunityToolkit.Mvvm.ComponentModel;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;
using YNarrative.Avalonia.ViewModels.Commands;

namespace YNarrative.Avalonia.ViewModels;

public partial class StartViewModel : ViewModelBase
{
    public ProjectCommands Commands { get; }

    public StartViewModel(ProjectCommands commands)
    {
        Commands = commands;
    }
}