using Microsoft.Extensions.DependencyInjection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Services;
using YNarrative.Avalonia.ViewModels;
using YNarrative.Avalonia.ViewModels.Commands;
using YNarrative.Avalonia.ViewModels.Tables;
using YNarrative.Avalonia.Views;

namespace YNarrative.Avalonia;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow window = new();
            ServiceCollection serviceCollection = new();
            
            // 存储服务
            serviceCollection.AddSingleton<ProjectStorage>();
            
            // 业务服务
            serviceCollection.AddSingleton<ProjectSessionService>();
            serviceCollection.AddSingleton<ConsoleService>();
            serviceCollection.AddSingleton<BakeValidationService>();
            serviceCollection.AddSingleton<IFilePicker>(_ => new AvaloniaFilePicker(window));
            
            serviceCollection.AddSingleton<ProjectDataService>();
            serviceCollection.AddSingleton<ChapterDataService>();
            serviceCollection.AddSingleton<CharacterDataService>();
            serviceCollection.AddSingleton<SceneDataService>();
            serviceCollection.AddSingleton<SceneLinkDataService>();
            serviceCollection.AddSingleton<LineDataService>();
            serviceCollection.AddSingleton<LineLinkDataService>();
            
            // 子 ViewModel
            serviceCollection.AddSingleton<ProjectCommands>();
            
            serviceCollection.AddSingleton<ChapterTableViewModel>();
            serviceCollection.AddSingleton<ChapterDetailViewModel>();
            serviceCollection.AddSingleton<CharacterTableViewModel>();
            serviceCollection.AddSingleton<CharacterDetailViewModel>();
            serviceCollection.AddSingleton<SceneTableViewModel>();
            serviceCollection.AddSingleton<SceneDetailViewModel>();
            serviceCollection.AddSingleton<SceneLinkTableViewModel>();
            serviceCollection.AddSingleton<SceneLinkDetailViewModel>();
            serviceCollection.AddSingleton<LineTableViewModel>();
            serviceCollection.AddSingleton<LineDetailViewModel>();
            serviceCollection.AddSingleton<LineLinkTableViewModel>();
            serviceCollection.AddSingleton<LineLinkDetailViewModel>();
            
            // 页面 ViewModel
            serviceCollection.AddSingleton<TabSelectionViewModel>();
            serviceCollection.AddSingleton<StatusBarViewModel>();
            serviceCollection.AddSingleton<ConsoleViewModel>();
            
            serviceCollection.AddSingleton<StartViewModel>();
            serviceCollection.AddSingleton<ProjectViewModel>();
            serviceCollection.AddSingleton<DataTableViewModel>();
            serviceCollection.AddSingleton<SceneGraphViewModel>();
            serviceCollection.AddSingleton<NodeGraphViewModel>();
            serviceCollection.AddSingleton<BakeViewModel>();
            
            // 主 ViewModel
            serviceCollection.AddSingleton<MainViewModel>();
            
            _serviceProvider = serviceCollection.BuildServiceProvider();
            
            window.DataContext = _serviceProvider.GetRequiredService<MainViewModel>();
            desktop.MainWindow = window;
            
            desktop.Exit += OnApplicationExit;
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private void OnApplicationExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        if (_serviceProvider is null) return;
        
        _serviceProvider.Dispose();
        _serviceProvider = null;
    }
}