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
        
        Rules.Add(new(BakeValidationRule.DuplicateUid, "UID 重复"));
        Rules.Add(new(BakeValidationRule.DuplicateBusinessId, "业务 ID 重复"));
        Rules.Add(new(BakeValidationRule.ProjectSettings, "项目设置"));
        Rules.Add(new(BakeValidationRule.ChapterData, "章节数据"));
        Rules.Add(new(BakeValidationRule.CharacterData, "角色数据"));
        Rules.Add(new(BakeValidationRule.SceneData, "场景数据"));
        Rules.Add(new(BakeValidationRule.SceneEntryLine, "入口台词"));
        Rules.Add(new(BakeValidationRule.SceneLinks, "场景连线"));
        Rules.Add(new(BakeValidationRule.LineReferences, "台词引用"));
        Rules.Add(new(BakeValidationRule.LineFlow, "台词出边"));
        Rules.Add(new(BakeValidationRule.OptionFields, "选项字段"));
        Rules.Add(new(BakeValidationRule.LineLinks, "台词连线"));
        Rules.Add(new(BakeValidationRule.Geometry, "节点坐标"));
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
                case LogLevel.Error:
                    _consoleService.Error(message);
                    break;

                case LogLevel.Warning:
                    _consoleService.Warning(message);
                    break;

                default:
                    _consoleService.Info(message);
                    break;
            }
        }

        int errors = issues.Count(issue => issue.Severity == LogLevel.Error);
        int warnings = issues.Count(issue => issue.Severity == LogLevel.Warning);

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