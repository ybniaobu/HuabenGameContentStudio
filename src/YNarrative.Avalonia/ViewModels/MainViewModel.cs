using Microsoft.Extensions.DependencyInjection;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Services;
using YNarrative.Avalonia.ViewModels.Commands;

namespace YNarrative.Avalonia.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public ProjectCommands ProjectCommands { get; }
    
    public TabSelectionViewModel TabSelection { get; }
    public ConsoleViewModel Console { get; }
    public StatusBarViewModel StatusBar { get; }
    
    public StartViewModel Start { get; }
    public ProjectViewModel Project { get; }
    public DataTableViewModel DataTable { get; }
    public SceneGraphViewModel SceneGraph { get; }
    public NodeGraphViewModel NodeGraph { get; }
    public BakeViewModel Bake { get; }
    
    public MainViewModel()
    {
        ProjectStorage projectStorage = new();
        ProjectSessionService projectSessionService = new(projectStorage);
        ConsoleService consoleService = new();
        BakeValidationService bakeValidationService = new(projectSessionService);
        AvaloniaFilePicker filePicker = new();
        
        ProjectDataService projectDataService = new(projectStorage);
        ChapterDataService chapterDataService = new(projectStorage);
        CharacterDataService characterDataService = new(projectStorage);
        SceneDataService sceneDataService = new(projectStorage);
        SceneLinkDataService sceneLinkDataService = new(projectStorage);
        LineDataService lineDataService = new(projectStorage);
        LineLinkDataService lineLinkDataService = new(projectStorage);

        ProjectCommands = new(filePicker, projectSessionService, consoleService);
        TabSelection = new();
        Console = new(consoleService);
        StatusBar = new();
        
        Start = new(ProjectCommands);
        Project = new(projectSessionService, projectDataService, consoleService);
        DataTable = new();
        SceneGraph = new(projectSessionService, sceneDataService, sceneLinkDataService, consoleService);
        NodeGraph = new(projectSessionService, lineDataService, lineLinkDataService, consoleService);
        Bake = new(filePicker, projectSessionService, bakeValidationService, consoleService);
    }

    [ActivatorUtilitiesConstructor]
    public MainViewModel(
        ProjectCommands projectCommands,
        TabSelectionViewModel tabSelection,
        ConsoleViewModel console,
        StatusBarViewModel statusBar,
        StartViewModel start,
        ProjectViewModel project,
        DataTableViewModel dataTable,
        SceneGraphViewModel sceneGraph,
        NodeGraphViewModel nodeGraph,
        BakeViewModel bake,
        ProjectSessionService projectSessionService)
    {
        ProjectCommands = projectCommands;
        TabSelection = tabSelection;
        Console = console;
        StatusBar = statusBar;
        Start = start;
        Project = project;
        DataTable = dataTable;
        SceneGraph = sceneGraph;
        NodeGraph = nodeGraph;
        Bake = bake;
        
        _projectSessionService = projectSessionService;
        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 状态
    // ================================================================================
    
    private readonly ProjectSessionService _projectSessionService;
    
    public bool IsProjectOpen => _projectSessionService.IsProjectOpened;
    
    private void OnProjectOpened()
    {
        OnPropertyChanged(nameof(IsProjectOpen));
    }
    
    private void OnProjectClosed()
    {
        OnPropertyChanged(nameof(IsProjectOpen));
    }
}