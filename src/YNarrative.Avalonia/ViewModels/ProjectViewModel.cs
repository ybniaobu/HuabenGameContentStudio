using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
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
        
        foreach (EnumOption<Locale> option in LocaleOptions)
        {
            SupportedLocaleOptions.Add(new LocaleSelectionViewModel(option.Value, option.DisplayName));
        }
    }
    
    // ================================================================================
    // 选项
    // ================================================================================
    
    public IReadOnlyList<EnumOption<Locale>> LocaleOptions { get; } =
    [
        new(Locale.ZhCn, "简体中文"),
        new(Locale.ZhTw, "繁体中文"),
        new(Locale.EnUs, "English"),
        new(Locale.JaJp, "日本語"),
        new(Locale.KoKr, "한국어")
    ];
    
    public ObservableCollection<LocaleSelectionViewModel> SupportedLocaleOptions { get; } = new();
    
    public IReadOnlyList<EnumOption<OutputFormat>> OutputFormatOptions { get; } =
    [
        new(Models.OutputFormat.Json, "JSON"),
        new(Models.OutputFormat.Sqlite, "SQLite"),
        new(Models.OutputFormat.Binary, "Binary")
    ];

    public IReadOnlyList<EnumOption<RuntimeLayout>> RuntimeLayoutOptions { get; } =
    [
        new(Models.RuntimeLayout.Adjacency, "Adjacency"),
        new(Models.RuntimeLayout.Csr, "CSR")
    ];

    public IReadOnlyList<EnumOption<BinaryLayout>> BinaryLayoutOptions { get; } =
    [
        new(Models.BinaryLayout.EdgeSet, "Edge Set"),
        new(Models.BinaryLayout.Csr, "CSR")
    ];
    
    // ================================================================================
    // 编辑字段
    // ================================================================================
    
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Author { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Version { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial EnumOption<Locale>? DefaultLocale { get; set; }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBinaryEnabled))]
    public partial EnumOption<OutputFormat>? OutputFormat { get; set; }

    [ObservableProperty]
    public partial EnumOption<RuntimeLayout>? RuntimeLayout { get; set; }

    [ObservableProperty]
    public partial EnumOption<BinaryLayout>? BinaryLayout { get; set; }

    public bool IsBinaryEnabled => OutputFormat?.Value == Models.OutputFormat.Binary;
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
    public DateTimeOffset CreateTime => _projectData[0].CreateTime;
    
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
            projectInfo.DefaultLocale = DefaultLocale!.Value;
            projectInfo.OutputFormat = OutputFormat!.Value;
            projectInfo.RuntimeLayout = RuntimeLayout!.Value;
            projectInfo.BinaryLayout = BinaryLayout!.Value;
            projectInfo.Description = Description.Trim();
            
            List<Locale> supportedLocales = SupportedLocaleOptions
                .Where(option => option.IsSelected)
                .Select(option => option.Value)
                .ToList();

            if (!supportedLocales.Contains(projectInfo.DefaultLocale))
            {
                supportedLocales.Add(projectInfo.DefaultLocale);
            }

            projectInfo.SupportedLocales = supportedLocales;

            _projectDataService.SaveProjectData(_projectData);
            StatusText = "项目已保存";
        }
        catch (Exception e)
        {
            StatusText = $"保存失败：{e.Message}";
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }
    
    partial void OnDefaultLocaleChanged(EnumOption<Locale>? value)
    {
        foreach (LocaleSelectionViewModel option in SupportedLocaleOptions)
        {
            option.IsDefault = value is not null && option.Value == value.Value;

            if (option.IsDefault)
            {
                option.IsSelected = true;
            }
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
        DefaultLocale = FindOption(LocaleOptions, projectInfo.DefaultLocale);
        OutputFormat = FindOption(OutputFormatOptions, projectInfo.OutputFormat);
        RuntimeLayout = FindOption(RuntimeLayoutOptions, projectInfo.RuntimeLayout);
        BinaryLayout = FindOption(BinaryLayoutOptions, projectInfo.BinaryLayout);
        Description = projectInfo.Description;
        
        foreach (LocaleSelectionViewModel option in SupportedLocaleOptions)
        {
            option.IsSelected = projectInfo.SupportedLocales.Contains(option.Value);
        }
        
        OnPropertyChanged(nameof(CreateTime));
        
        StatusText = $"项目已打开：{projectInfo.Name}";
    }

    private static EnumOption<T> FindOption<T>(IReadOnlyList<EnumOption<T>> options, T value) where T : struct, Enum
    {
        foreach (EnumOption<T> option in options)
        {
            if (EqualityComparer<T>.Default.Equals(option.Value, value))
            {
                return option;
            }
        }
        
        throw new InvalidOperationException($"没有找到枚举选项：{value}");
    }
}