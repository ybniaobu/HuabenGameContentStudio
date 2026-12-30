using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huaben.Desktop.Models;
using Huaben.Desktop.Services;

namespace Huaben.Desktop.ViewModels;

public partial class BakeRuleOption : ObservableObject
{
    public BakeValidationRule Rule { get; }
    public string DisplayName { get; }

    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    public BakeRuleOption(BakeValidationRule rule, string displayName)
    {
        Rule = rule;
        DisplayName = displayName;
    }
}

public partial class BakeViewModel : ViewModelBase
{
    private readonly IFilePicker _filePicker;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly ProjectDataService _projectDataService;
    private readonly ConsoleService _consoleService;
    
    public BakeViewModel(
        IFilePicker filePicker,
        ProjectSessionService projectSessionService,
        ProjectDataService projectDataService,
        ConsoleService consoleService)
    {
        _filePicker = filePicker;
        
        _projectSessionService = projectSessionService;
        _projectDataService = projectDataService;
        _consoleService = consoleService;
        
        projectSessionService.ProjectOpened += OnProjectOpened;
        projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    public OutputFormat[] OutputFormatOptions { get; } = Enum.GetValues<OutputFormat>();
    public RuntimeLayout[] RuntimeLayoutOptions { get; } = Enum.GetValues<RuntimeLayout>();
    public BinaryLayout[] BinaryLayoutOptions { get; } = Enum.GetValues<BinaryLayout>();
    
    public ObservableCollection<BakeRuleOption> Rules { get; } = 
    [
        new (BakeValidationRule.ChapterTitleRequired, "章节标题缺失"),
        new (BakeValidationRule.CharacterNameRequired, "角色姓名缺失"),
        new (BakeValidationRule.CharacterUnused, "未使用角色检查"),
        new (BakeValidationRule.SceneChapterRequired, "场景章节引用缺失或错误"),
        new (BakeValidationRule.SceneEntryLineRequired, "场景入口台词缺失或错误"),
        new (BakeValidationRule.SceneEntryLineReferenceMatch, "入口台词归属匹配"),
        new (BakeValidationRule.LineChapterRequired, "台词章节引用缺失或错误"),
        new (BakeValidationRule.LineSceneRequired, "台词场景引用缺失或错误"),
        new (BakeValidationRule.LineSceneReferenceMatch, "台词场景归属匹配"),
        new (BakeValidationRule.LineDisplayTypeConsistency, "台词显示类型检查"),
        new (BakeValidationRule.LineFlowTypeConsistency, "台词流向类型检查"),
        new (BakeValidationRule.LineStatus, "台词状态检查"),
        new (BakeValidationRule.LineGraphReachability, "台词图可达性检查"),
        new (BakeValidationRule.LineLinkSelfLoop, "台词连线自循环检查"),
        new (BakeValidationRule.LineLinkSequence, "台词连线顺序检查")
    ];
    
    public ObservableCollection<BakeIssue> ValidationIssues { get; } = new();
    
    public bool HasValidationIssues => ValidationIssues.Count > 0;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBinaryEnabled))]
    public partial OutputFormat OutputFormat { get; set; } = OutputFormat.Json;

    [ObservableProperty]
    public partial RuntimeLayout RuntimeLayout { get; set; } = RuntimeLayout.Adjacency;

    [ObservableProperty]
    public partial BinaryLayout BinaryLayout { get; set; } = BinaryLayout.EdgeSet;

    public bool IsBinaryEnabled => OutputFormat == OutputFormat.Binary;

    [RelayCommand]
    private void Validate()
    {
        ValidateRules(out int errorCount, out int warningCount);
        _consoleService.Info($"校验完成：{errorCount} 个错误，{warningCount} 个警告。");
    }

    [RelayCommand]
    private async Task Bake()
    {
        string? directory = await _filePicker.PickFolderAsync("选择烘焙输出目录");
        if (string.IsNullOrWhiteSpace(directory)) return;
        
        if (OutputFormat != OutputFormat.Json)
        {
            _consoleService.Error("烘焙失败：项目输出格式不是 JSON，请先在项目设置中改为 JSON。");
            return;
        }

        ValidateRules(out int errorCount, out int warningCount);

        if (errorCount > 0)
        {
            _consoleService.Error($"烘焙已阻止：存在 {errorCount} 个错误，{warningCount} 个警告。");
            return;
        }

        try
        {
            SaveBakeSettings(); // TODO：加入保存功能后，移出
            
            JsonBakeWriter.Write(_projectSessionService, directory);
            _consoleService.Info($"正在烘焙：存在 {errorCount} 个错误，{warningCount} 个警告。");
            _consoleService.Info($"烘焙完成：{directory}");
        }
        catch (Exception e)
        {
            _consoleService.Error($"烘焙失败：{e.Message}");
        }
    }
    
    private void OnProjectOpened()
    {
        ProjectInfo project = _projectSessionService.ProjectData[0];

        OutputFormat = project.OutputFormat;
        RuntimeLayout = project.RuntimeLayout;
        BinaryLayout = project.BinaryLayout;
    }
    
    private void OnProjectClosed()
    {
        ValidationIssues.Clear();
        OnPropertyChanged(nameof(HasValidationIssues));
    }
    
    private void ValidateRules(out int errorCount, out int warningCount)
    {
        errorCount = 0;
        warningCount = 0;

        HashSet<BakeValidationRule> enabledRules = Rules
            .Where(rule => rule.IsEnabled)
            .Select(rule => rule.Rule)
            .ToHashSet();

        IReadOnlyList<BakeIssue> issues = BakeValidator.Validate(_projectSessionService, enabledRules);
        ValidationIssues.Clear();

        foreach (BakeIssue issue in issues)
        {
            ValidationIssues.Add(issue);

            switch (issue.Severity)
            {
                case BakeIssueSeverity.Error:
                    errorCount++;
                    break;

                case BakeIssueSeverity.Warning:
                    warningCount++;
                    break;
            }
        }
        
        OnPropertyChanged(nameof(HasValidationIssues));
    }
    
    private void SaveBakeSettings()
    {
        ProjectInfo project = _projectSessionService.ProjectData[0];

        project.OutputFormat = OutputFormat;
        project.RuntimeLayout = RuntimeLayout;
        project.BinaryLayout = BinaryLayout;
        project.UpdatedAt = DateTimeOffset.UtcNow;

        _projectDataService.SaveProjectData(_projectSessionService.ProjectData);
    }
}
