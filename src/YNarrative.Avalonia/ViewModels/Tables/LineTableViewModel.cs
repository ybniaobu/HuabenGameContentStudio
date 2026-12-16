using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Data.Sqlite;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示 <c>lines</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="LineInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class LineTableRow : ObservableObject
{
    public long Uid { get; }

    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? ChapterUid { get; set; }
    
    [ObservableProperty]
    public partial string ChapterId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? SceneUid { get; set; }
    
    [ObservableProperty]
    public partial string SceneId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? CharacterUid { get; set; }
    
    [ObservableProperty]
    public partial string CharacterId { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayTypeText))]
    public partial LineDisplayType DisplayType { get; set; }

    public string DisplayTypeText => DisplayType.ToDisplayName();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FlowTypeText))]
    public partial LineFlowType FlowType { get; set; }

    public string FlowTypeText => FlowType.ToDisplayName();

    [ObservableProperty]
    public partial string DefaultText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool Once { get; set; }

    [ObservableProperty]
    public partial string VisibleIf { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EnabledIf { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Color { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PositionText))]
    public partial float PosX { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PositionText))]
    public partial float PosY { get; set; }
    
    public string PositionText => $"({PosX:F2}, {PosY:F2})";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial Status Status { get; set; }

    public string StatusText => Status.ToDisplayName();
    
    [ObservableProperty]
    public partial string CreatedAt { get; set; }
    
    [ObservableProperty]
    public partial string UpdatedAt { get; set; }

    /// <summary>
    /// 使用台词数据初始化表格行。
    /// </summary>
    /// <param name="line">台词数据。</param>
    public LineTableRow(LineInfo line)
    {
        Uid = line.Uid;
        CreatedAt = line.CreatedAt.ToDisplayText();
        Update(line);
    }

    /// <summary>
    /// 使用最新的场景连线数据更新当前行。
    /// </summary>
    /// <param name="line">最新的场景连线数据。</param>
    public void Update(LineInfo line)
    {
        Id = line.Id;
        ChapterUid = line.ChapterUid;
        ChapterId = line.ChapterId;
        SceneUid = line.SceneUid;
        SceneId = line.SceneId;
        CharacterUid = line.CharacterUid;
        CharacterId = line.CharacterId;
        DisplayType = line.DisplayType;
        FlowType = line.FlowType;
        DefaultText = line.DefaultText;
        Once = line.Once;
        VisibleIf = line.VisibleIf;
        EnabledIf = line.EnabledIf;
        Note = line.Note;
        Color = line.Color;
        PosX = line.PosX;
        PosY = line.PosY;
        Status = line.Status;
        UpdatedAt = line.UpdatedAt.ToDisplayText();
    }
}

/// <summary>
/// 表示 <c>lines</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class LineTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<CharacterInfo> _characterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<LineInfo> _lineData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly LineDataService _lineDataService;
    private readonly ConsoleService _consoleService;

    public LineTableViewModel(
        ProjectSessionService projectSessionService, 
        LineDataService lineDataService, 
        ConsoleService consoleService)
    {
        _chapterData = projectSessionService.ChapterData;
        _characterData = projectSessionService.CharacterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        
        _projectSessionService = projectSessionService;
        _lineDataService = lineDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================

    public ObservableCollection<LineTableRow> Rows { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial LineTableRow? SelectedRow { get; set; }

    [ObservableProperty]
    public partial int SelectedRowIndex { get; set; } = -1;

    public bool HasSelectedRow => SelectedRow is not null;
    
    public ObservableCollection<StringOption> ChapterOptions { get; } = new();
    public ObservableCollection<StringOption> SceneOptions { get; } = new();
    
    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }

    [ObservableProperty]
    public partial StringOption? SelectedSceneOption { get; set; }
    
    // ================================================================================
    // 命令
    // ================================================================================

    /// <summary>
    /// 添加新台词。
    /// </summary>
    /// <remarks>
    /// 选中场景时自动生成 <c>ch*_s*_l*</c> 格式的业务 ID，全部或未归档时生成 <c>ch00_s0000_l000000</c>。
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.LineData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddLine()
    {
        if (SelectedChapterOption is null) return;
        if (SelectedSceneOption is null) return;
        
        string chapterId = SelectedChapterOption.Id;
        string sceneId = SelectedSceneOption.Id;
        bool chapterUnassigned = chapterId == OptionIds.Unassigned || chapterId == OptionIds.All;
        bool sceneUnassigned = sceneId == OptionIds.Unassigned || sceneId == OptionIds.All;
        ChapterInfo? chapter = chapterUnassigned ? null : _chapterData[chapterId];
        SceneInfo? scene = sceneUnassigned ? null : _sceneData[sceneId];

        LineInfo line = new()
        {
            Uid = UidGenerator.CreateUid(),
            Id = NextLineId(chapter?.Id, scene?.Id), // 【书签】加入场景未选择但章节已选择的情况
            ChapterUid = sceneUnassigned ? chapter?.Uid : scene?.ChapterUid,
            ChapterId = (sceneUnassigned ? chapter?.Id : scene?.ChapterId) ?? string.Empty,
            SceneUid = scene?.Uid,
            SceneId = scene?.Id ?? string.Empty,
            CharacterUid = null,
            CharacterId = string.Empty,
            DisplayType = LineDisplayType.Common,
            FlowType = LineFlowType.Next,
            DefaultText = string.Empty,
            Once = false,
            VisibleIf = string.Empty,
            EnabledIf = string.Empty,
            Note = string.Empty,
            Color = string.Empty,
            PosX = 0,
            PosY = 0,
            Status = Status.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        
        try
        {
            _lineDataService.AddLine(line); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加台词失败: {e.Message}");
            return;
        }

        _lineData.Add(line);
        LineTableRow row = new(line);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    [RelayCommand]
    private void DeleteLine()
    {
        LineTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        LineInfo line = _lineData[selected.Id];
        
        try
        {
            _lineDataService.DeleteLine(line); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除台词失败: {e.Message}");
            return;
        }
        
        _lineData.Remove(line);
        int index = SelectedRowIndex;
        Rows.RemoveAt(SelectedRowIndex);  // 删除后会自动将 SelectedRowIndex 设置为 -1

        // 如果删除的是最后一行，则选中前一行，否则选中当前行
        SelectedRowIndex = Rows.Count == 0 ? -1 : Math.Min(index, Rows.Count - 1);
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================

    /// <summary>
    /// 当项目打开时刷新章节选项。
    /// </summary>
    private void OnProjectOpened()
    {
        RefreshChapterOptions();
    }

    /// <summary>
    /// 当项目关闭时清空表格数据和选项。
    /// </summary>
    private void OnProjectClosed()
    {
        SelectedRowIndex = -1;
        Rows.Clear();
        
        SelectedChapterOption = null;
        SelectedSceneOption = null;
        ChapterOptions.Clear();
        SceneOptions.Clear();
    }
    
    /// <summary>
    /// 当选中的章节选项改变时刷新场景选项。
    /// </summary>
    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        RefreshSceneOptions();
    }

    /// <summary>
    /// 当选中的场景选项改变时刷新表格。
    /// </summary>
    partial void OnSelectedSceneOptionChanged(StringOption? value)
    {
        ApplyFilter();
    }
    
    /// <summary>
    /// 重新生成章节选项并保留当前选中的章节。
    /// </summary>
    public void RefreshChapterOptions()
    {
        ChapterOptions.Clear();
        ChapterOptions.Add(new StringOption(OptionIds.All, "全部台词"));
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档台词"));

        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo chapter = _chapterData[i];
            ChapterOptions.Add(new StringOption(chapter.Id, 
                $"{BusinessIdFormatter.GetChapterName(chapter.Id)} {chapter.Title}"));
        }

        string? selectedChapterId = SelectedChapterOption?.Id;
        SelectedChapterOption = ChapterOptions.FirstOrDefault(option => option.Id == selectedChapterId)
                                ?? ChapterOptions[0];

        RefreshSceneOptions();
    }

    /// <summary>
    /// 重新生成场景选项并保留当前选中的场景。
    /// </summary>
    private void RefreshSceneOptions()
    {
        if (SelectedChapterOption is null) return;
        string selectedChapterId = SelectedChapterOption.Id;
        bool unassigned = selectedChapterId == OptionIds.Unassigned;
        bool all = selectedChapterId == OptionIds.All;
        ChapterInfo? chapter = unassigned || all ? null : _chapterData[selectedChapterId];
        
        SceneOptions.Clear();
        SceneOptions.Add(new StringOption(OptionIds.All, "全部台词"));
        SceneOptions.Add(new StringOption(OptionIds.Unassigned, "未归档台词"));

        for (int i = 0; i < _sceneData.Count; i++)
        {
            SceneInfo scene = _sceneData[i];

            if (unassigned && scene.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && scene.ChapterUid != chapter.Uid)
            {
                continue;
            }

            SceneOptions.Add(new StringOption(scene.Id, 
                $"{BusinessIdFormatter.GetSceneName(scene.Id)} {scene.Title}"));
        }

        string? selectedSceneId = SelectedSceneOption?.Id;
        SelectedSceneOption = SceneOptions.FirstOrDefault(option => option.Id == selectedSceneId)
            ?? SceneOptions[0];

        ApplyFilter();
    }

    /// <summary>
    /// 按当前章节和场景选项重建台词表格行。
    /// </summary>
    /// <remarks>
    /// TODO: 每次筛选变化时都是清除所有行后重新添加，未来实现虚拟化时同时优化。
    /// </remarks>
    private void ApplyFilter()
    {
        if (SelectedChapterOption is null) return;
        if (SelectedSceneOption is null) return;
        
        string selectedChapterId = SelectedChapterOption.Id;
        string selectedSceneId = SelectedSceneOption.Id;
        bool unassignedChapter = selectedChapterId == OptionIds.Unassigned;
        bool allChapter = selectedChapterId == OptionIds.All;
        bool unassignedScene = selectedSceneId == OptionIds.Unassigned;
        bool allScene = selectedSceneId == OptionIds.All;

        ChapterInfo? chapter = unassignedChapter || allChapter ? null : _chapterData[selectedChapterId];
        SceneInfo? scene = unassignedScene || allScene ? null : _sceneData[selectedSceneId];
        
        SelectedRow = null;
        Rows.Clear();

        for (int i = 0; i < _lineData.Count; i++)
        {
            LineInfo line = _lineData[i];

            if (unassignedChapter && line.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && line.ChapterUid != chapter.Uid)
            {
                continue;
            }

            if (unassignedScene && line.SceneUid is not null)
            {
                continue;
            }

            if (scene is not null && line.SceneUid != scene.Uid)
            {
                continue;
            }

            Rows.Add(new LineTableRow(line));
        }
    }

    /// <summary>
    /// 生成下一个台词 ID。
    /// </summary>
    /// <param name="chapterId">章节 ID。</param>
    /// <param name="sceneId">场景 ID。</param>
    /// <returns>形如 <c>ch01_s0001_l000001</c> 的下一个台词 ID。</returns>
    private string NextLineId(string? chapterId, string? sceneId)
    {
        string prefix = string.IsNullOrWhiteSpace(chapterId)
            ? "ch00_s0000_l"
            : $"{chapterId}_s0000_l";
        
        prefix = string.IsNullOrWhiteSpace(sceneId)
            ? prefix
            : $"{sceneId}_l";
        
        int maxNumber = 0;

        for (int i = 0; i < _lineData.Count; i++)
        {
            LineInfo line = _lineData[i];
            if (!line.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (int.TryParse(line.Id.AsSpan(prefix.Length), out int number))
            {
                maxNumber = Math.Max(maxNumber, number);
            }
        }

        return $"{prefix}{maxNumber + 1:000000}";
    }
}
