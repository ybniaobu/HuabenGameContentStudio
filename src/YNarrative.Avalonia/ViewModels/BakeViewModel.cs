using System;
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
    }
    
    public ObservableCollection<BakeRuleOption> Rules { get; } = 
    [
        new (BakeValidationRule.ChapterTitleRequired, "章节标题缺失"),
        new (BakeValidationRule.CharacterNameRequired, "角色姓名缺失"),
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

    [ObservableProperty]
    public partial string OutputDirectory { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; set; } = "尚未校验";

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
        IReadOnlyList<BakeIssue> issues = ValidateRules();

        int errors = issues.Count(issue => issue.Severity == BakeIssueSeverity.Error);
        int warnings = issues.Count(issue => issue.Severity == BakeIssueSeverity.Warning);

        StatusText = $"校验完成：{errors} 个错误，{warnings} 个警告";
    }

    private IReadOnlyList<BakeIssue> ValidateRules()
    {
        HashSet<BakeValidationRule> enabledRules = Rules
            .Where(rule => rule.IsEnabled)
            .Select(rule => rule.Rule)
            .ToHashSet();

        IReadOnlyList<BakeIssue> issues = _validationService.Validate(enabledRules);

        foreach (BakeIssue issue in issues)
        {
            string message = $"[{issue.EntityInfo}] {issue.Message}";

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

        return issues;
    }

    [RelayCommand]
    private void Bake()
    {
        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            StatusText = "请选择输出目录";
            _consoleService.Error("烘焙失败：没有选择输出目录。");
            return;
        }

        if (!_projectSessionService.IsProjectOpened ||
            _projectSessionService.ProjectData.Count == 0)
        {
            StatusText = "没有打开项目";
            _consoleService.Error("烘焙失败：没有打开项目。");
            return;
        }

        ProjectInfo project = _projectSessionService.ProjectData[0];
        if (project.OutputFormat != OutputFormat.Json)
        {
            StatusText = "当前只支持 JSON 烘焙";
            _consoleService.Error(
                "烘焙失败：项目输出格式不是 JSON，请先在项目设置中改为 JSON。");
            return;
        }

        IReadOnlyList<BakeIssue> issues = ValidateRules();
        int errors = issues.Count(
            issue => issue.Severity == BakeIssueSeverity.Error);

        if (errors > 0)
        {
            StatusText = $"烘焙已阻止：{errors} 个错误";
            _consoleService.Error($"烘焙已阻止：存在 {errors} 个错误。");
            return;
        }

        try
        {
            JsonBakeWriter.Write(_projectSessionService, OutputDirectory);
            StatusText = $"烘焙完成：{OutputDirectory}";
            _consoleService.Info($"烘焙完成：{OutputDirectory}");
        }
        catch (Exception e)
        {
            StatusText = $"烘焙失败：{e.Message}";
            _consoleService.Error($"烘焙失败：{e.Message}");
        }
    }

    private void OnProjectClosed()
    {
        OutputDirectory = string.Empty;
        StatusText = "尚未校验";
    }
}
