using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels;

public partial class ProjectViewModel : ViewModelBase
{
    private readonly TableData<ProjectInfo> _projectData;
    
    private readonly ProjectDataService _projectDataService;
    private readonly ConsoleService _consoleService;
    
    public ProjectViewModel(
        ProjectSessionService projectSessionService,
        ProjectDataService projectDataService, 
        ConsoleService consoleService)
    {
        _projectData = projectSessionService.ProjectData;
        
        _projectDataService = projectDataService;
        _consoleService = consoleService;
        
        projectSessionService.ProjectOpened += OnProjectOpened;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public Locale[] LocaleOptions { get; } = Enum.GetValues<Locale>();
    public OutputFormat[] OutputFormatOptions { get; } = Enum.GetValues<OutputFormat>();
    public RuntimeLayout[] RuntimeLayoutOptions { get; } = Enum.GetValues<RuntimeLayout>();
    public BinaryLayout[] BinaryLayoutOptions { get; } = Enum.GetValues<BinaryLayout>();
    
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Author { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Version { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial Locale DefaultLocale { get; set; } = Locale.ZhCn;
    
    [ObservableProperty]
    public partial Locale FallbackLocale { get; set; } = Locale.EnUs;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBinaryEnabled))]
    public partial OutputFormat OutputFormat { get; set; } = OutputFormat.Json;

    [ObservableProperty]
    public partial RuntimeLayout RuntimeLayout { get; set; } = RuntimeLayout.Adjacency;

    [ObservableProperty]
    public partial BinaryLayout BinaryLayout { get; set; } = BinaryLayout.EdgeSet;

    public bool IsBinaryEnabled => OutputFormat == OutputFormat.Binary;
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
    public string CreatedAt => _projectData[0].CreatedAt.ToDisplayText();
    
    public string UpdatedAt => _projectData[0].UpdatedAt.ToDisplayText();
    
    
    // TODO: 放入 StatusBarViewModel 中
    [ObservableProperty]
    public partial string StatusText { get; set; } = "未打开项目";
    
    // ================================================================================
    // 命令
    // ================================================================================
    
    [RelayCommand]
    private void SaveProject()
    {
        try
        {
            ProjectInfo projectInfo = _projectData[0];
            projectInfo.Name = Name.Trim();
            projectInfo.Author = Author.Trim();
            projectInfo.Version = Version.Trim();
            projectInfo.DefaultLocale = DefaultLocale;
            projectInfo.FallbackLocale = FallbackLocale;
            projectInfo.OutputFormat = OutputFormat;
            projectInfo.RuntimeLayout = RuntimeLayout;
            projectInfo.BinaryLayout = BinaryLayout;
            projectInfo.Description = Description.Trim();
            projectInfo.Note = Note.Trim();
            projectInfo.UpdatedAt = DateTimeOffset.UtcNow;
            
            OnPropertyChanged(nameof(UpdatedAt)); // TODO: 每次保存更新
            
            _projectDataService.SaveProjectData(_projectData);
            StatusText = "项目已保存";
        }
        catch (Exception e)
        {
            StatusText = $"保存失败：{e.Message}";
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================
    
    private void OnProjectOpened()
    {
        ProjectInfo projectInfo = _projectData[0];
        Name = projectInfo.Name;
        Author = projectInfo.Author;
        Version = projectInfo.Version;
        DefaultLocale = projectInfo.DefaultLocale;
        FallbackLocale = projectInfo.FallbackLocale;
        OutputFormat = projectInfo.OutputFormat;
        RuntimeLayout = projectInfo.RuntimeLayout;
        BinaryLayout = projectInfo.BinaryLayout;
        Description = projectInfo.Description;
        Note = projectInfo.Note;
        
        OnPropertyChanged(nameof(CreatedAt));
        OnPropertyChanged(nameof(UpdatedAt));
        
        StatusText = $"项目已打开：{projectInfo.Name}";
    }
}