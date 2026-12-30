using CommunityToolkit.Mvvm.ComponentModel;
using Huaben.Desktop.Data;
using Huaben.Desktop.Models;
using Huaben.Desktop.Services;
using Huaben.Desktop.ViewModels.Commands;

namespace Huaben.Desktop.ViewModels;

public partial class StartViewModel : ViewModelBase
{
    public ProjectCommands Commands { get; }

    public StartViewModel(ProjectCommands commands)
    {
        Commands = commands;
    }
}