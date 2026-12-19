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
/// 表示 <c>line_links</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="LineLinkInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class LineLinkTableRow : ObservableObject
{
    public long Uid { get; }
    
    [ObservableProperty]
    public partial long? ChapterUid { get; set; }
    
    [ObservableProperty]
    public partial string ChapterId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? SceneUid { get; set; }
    
    [ObservableProperty]
    public partial string SceneId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? FromLineUid { get; set; }
    
    [ObservableProperty]
    public partial string FromLineId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? ToLineUid { get; set; }
    
    [ObservableProperty]
    public partial string ToLineId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int Seq { get; set; }

    [ObservableProperty]
    public partial string Label { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Color { get; set; } = string.Empty;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StyleText))]
    public partial LinkStyle Style { get; set; } = LinkStyle.Solid;
    
    public string StyleText => Style.ToDisplayName();

    /// <summary>
    /// 使用台词连线数据初始化表格行。
    /// </summary>
    /// <param name="lineLink">台词连线。</param>
    public LineLinkTableRow(LineLinkInfo lineLink)
    {
        Uid = lineLink.Uid;
        Update(lineLink);
    }

    /// <summary>
    /// 使用最新的台词连线数据更新当前行。
    /// </summary>
    /// <param name="lineLink">最新的台词连线。</param>
    public void Update(LineLinkInfo lineLink)
    {
        ChapterUid = lineLink.ChapterUid;
        ChapterId = lineLink.ChapterId;
        SceneUid = lineLink.SceneUid;
        SceneId = lineLink.SceneId;
        FromLineUid = lineLink.FromLineUid;
        FromLineId = lineLink.FromLineId;
        ToLineUid = lineLink.ToLineUid;
        ToLineId = lineLink.ToLineId;
        Seq = lineLink.Seq;
        Label = lineLink.Label;
        Note = lineLink.Note;
        Color = lineLink.Color;
        Style = lineLink.Style;
    }
}

/// <summary>
/// 表示 <c>line_links</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class LineLinkTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<LineInfo> _lineData;
    private readonly UidTableData<LineLinkInfo> _lineLinkData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly LineLinkDataService _lineLinkDataService;
    private readonly ConsoleService _consoleService;

    public LineLinkTableViewModel(
        ProjectSessionService projectSessionService,
        LineLinkDataService lineLinkDataService,
        ConsoleService consoleService)
    {
        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        _lineLinkData = projectSessionService.LineLinkData;
        
        _projectSessionService = projectSessionService;
        _lineLinkDataService = lineLinkDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }

    public ObservableCollection<LineLinkTableRow> Rows { get; } = new();
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial LineLinkTableRow? SelectedRow { get; set; }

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
    /// 添加新台词连线。
    /// </summary>
    /// <remarks>
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.LineLinkData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddLineLink()
    {
        if (SelectedChapterOption is null) return;
        if (SelectedSceneOption is null) return;
        
        string chapterId = SelectedChapterOption.Id;
        string sceneId = SelectedSceneOption.Id;
        bool chapterUnassigned = chapterId == OptionIds.Unassigned || chapterId == OptionIds.All;
        bool sceneUnassigned = sceneId == OptionIds.Unassigned || sceneId == OptionIds.All;
        ChapterInfo? chapter = chapterUnassigned ? null : _chapterData[chapterId];
        SceneInfo? scene = sceneUnassigned ? null : _sceneData[sceneId];

        LineLinkInfo lineLink = new()
        {
            Uid = UidGenerator.CreateUid(),
            ChapterUid = sceneUnassigned ? chapter?.Uid : scene?.ChapterUid,
            ChapterId = sceneUnassigned ? chapter?.Id ?? string.Empty : scene?.ChapterId ?? string.Empty,
            SceneUid = scene?.Uid,
            SceneId = scene?.Id ?? string.Empty,
            FromLineUid = null,
            FromLineId = string.Empty,
            ToLineUid = null,
            ToLineId = string.Empty,
            Seq = 1,
            Label = string.Empty,
            Note = string.Empty,
            Color = string.Empty,
            Style = LinkStyle.Solid
        };
        
        try
        {
            _lineLinkDataService.AddLineLink(lineLink); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加台词连线失败: {e.Message}");
            return;
        }

        _lineLinkData.Add(lineLink);
        LineLinkTableRow row = new(lineLink);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    /// <summary>
    /// 删除当前选中的台词连线。
    /// </summary>
    /// <remarks>
    /// 删除顺序为数据库、上下文、表格行。
    /// 删除后优先选中原位置的行，如果删除的是最后一行，则选中前一行。
    /// </remarks>
    [RelayCommand]
    private void DeleteLineLink()
    {
        LineLinkTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        LineLinkInfo lineLink = _lineLinkData[selected.Uid];
        
        try
        {
            _lineLinkDataService.DeleteLineLink(lineLink); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除台词连线失败: {e.Message}");
            return;
        }
        
        _lineLinkData.Remove(lineLink);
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
        ChapterOptions.Add(new StringOption(OptionIds.All, "全部台词连线"));
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档台词连线"));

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
        SceneOptions.Add(new StringOption(OptionIds.All, "全部台词连线"));
        SceneOptions.Add(new StringOption(OptionIds.Unassigned, "未归档台词连线"));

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

        for (int i = 0; i < _lineLinkData.Count; i++)
        {
            LineLinkInfo lineLink = _lineLinkData[i];

            if (unassignedChapter && lineLink.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && lineLink.ChapterUid != chapter.Uid)
            {
                continue;
            }

            if (unassignedScene && lineLink.SceneUid is not null)
            {
                continue;
            }

            if (scene is not null && lineLink.SceneUid != scene.Uid)
            {
                continue;
            }

            Rows.Add(new LineLinkTableRow(lineLink));
        }
    }
}
