using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels;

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
    private readonly BakeValidationService _validationService;
    private readonly ConsoleService _consoleService;
    
    public BakeViewModel(
        IFilePicker filePicker,
        ProjectSessionService projectSessionService,
        BakeValidationService validationService,
        ConsoleService consoleService)
    {
        _filePicker = filePicker;
        
        _projectSessionService = projectSessionService;
        _validationService = validationService;
        _consoleService = consoleService;

        _projectSessionService.ProjectClosed += OnProjectClosed;
        
        Rules.Add(new(BakeValidationRule.ChapterTitleRequired, "章节标题"));
        Rules.Add(new(BakeValidationRule.CharacterNameRequired, "角色名称"));
        Rules.Add(new(BakeValidationRule.SceneChapterRequired, "场景章节引用"));
        Rules.Add(new(BakeValidationRule.SceneEntryLineRequired, "场景入口台词"));
        Rules.Add(new(BakeValidationRule.SceneEntryLineReferenceMatch, "入口台词归属"));
        Rules.Add(new(BakeValidationRule.LineChapterRequired, "台词章节引用"));
        Rules.Add(new(BakeValidationRule.LineSceneRequired, "台词场景引用"));
        Rules.Add(new(BakeValidationRule.LineSceneReferenceMatch, "台词场景归属"));
        Rules.Add(new(BakeValidationRule.LineDisplayTypeCheck, "台词显示类型"));
        Rules.Add(new(BakeValidationRule.LineFlowTypeCheck, "台词流向"));
        Rules.Add(new(BakeValidationRule.LineStatusCheck, "台词状态"));
        Rules.Add(new(BakeValidationRule.LineRedundant, "冗余台词"));
        Rules.Add(new(BakeValidationRule.LineEndCheck, "台词终点可达"));
        Rules.Add(new(BakeValidationRule.LineLinkSelfLoopCheck, "台词连线自循环"));
        Rules.Add(new(BakeValidationRule.LineLinkSequenceCheck, "台词连线顺序"));
        Rules.Add(new(BakeValidationRule.ColorFormat, "颜色格式"));
    }
    
    public ObservableCollection<BakeRuleOption> Rules { get; } = new();

    [ObservableProperty]
    public partial string OutputDirectory { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; set; } = "尚未校验";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [RelayCommand]
    private async Task BrowseOutput()
    {
        string? directory = await _filePicker.PickFolderAsync("选择烘焙输出目录");

        if (!string.IsNullOrWhiteSpace(directory))
        {
            OutputDirectory = directory;
        }
    }

    [RelayCommand]
    private void Validate()
    {
        HashSet<BakeValidationRule> enabledRules = Rules
            .Where(rule => rule.IsEnabled)
            .Select(rule => rule.Rule)
            .ToHashSet();

        IReadOnlyList<BakeIssue> issues =
            _validationService.Validate(enabledRules);

        foreach (BakeIssue issue in issues)
        {
            string message = $"[{issue.Entity}] {issue.Message}";

            switch (issue.Severity)
            {
                case BakeIssueSeverity.Error:
                    _consoleService.Error(message);
                    break;

                case BakeIssueSeverity.Warning:
                    _consoleService.Warning(message);
                    break;

                default:
                    _consoleService.Info(message);
                    break;
            }
        }

        int errors = issues.Count(issue => issue.Severity == BakeIssueSeverity.Error);
        int warnings = issues.Count(issue => issue.Severity == BakeIssueSeverity.Warning);

        StatusText = $"校验完成：{errors} 个错误，{warnings} 个警告";
    }

    [RelayCommand]
    private void Bake()
    {
        StatusText = "烘焙框架已就绪，导出器尚未接入";
        _consoleService.Info("烘焙：框架已就绪，导出器尚未接入");
    }

    private void OnProjectClosed()
    {
        OutputDirectory = string.Empty;
        StatusText = "尚未校验";
    }
}
