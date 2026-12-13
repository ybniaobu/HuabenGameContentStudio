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
    public partial long? SceneUid { get; set; }
    
    [ObservableProperty]
    public partial long? FromLine { get; set; }
    
    [ObservableProperty]
    public partial long? ToLine { get; set; }

    [ObservableProperty]
    public partial int Seq { get; set; }

    [ObservableProperty]
    public partial string Label { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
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
        SceneUid = lineLink.SceneUid;
        FromLine = lineLink.FromLine;
        ToLine = lineLink.ToLine;
        Seq = lineLink.Seq;
        Label = lineLink.Label;
        Note = lineLink.Note;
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
    private readonly LogService _logService;

    public LineLinkTableViewModel(
        ProjectSessionService projectSessionService,
        LineLinkDataService lineLinkDataService,
        LogService logService)
    {
        _logService = logService;
        _projectSessionService = projectSessionService;
        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        _lineLinkData = projectSessionService.LineLinkData;
        _lineLinkDataService = lineLinkDataService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }

    public ObservableCollection<LineLinkTableRow> Rows { get; } = new();
    public ObservableCollection<StringOption> ChapterOptions { get; } = new();
    public ObservableCollection<StringOption> SceneOptions { get; } = new();

    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }

    [ObservableProperty]
    public partial StringOption? SelectedSceneOption { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial LineLinkTableRow? SelectedRow { get; set; }

    [ObservableProperty]
    public partial int SelectedRowIndex { get; set; } = -1;

    public bool HasSelectedRow => SelectedRow is not null;

    public void RefreshChapterOptions()
    {
        string? selectedChapterId = SelectedChapterOption?.Id;

        ChapterOptions.Clear();
        ChapterOptions.Add(new StringOption(null, "全部章节"));
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档"));

        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo chapter = _chapterData[i];
            ChapterOptions.Add(new StringOption(chapter.Id, $"{chapter.Id} {chapter.Title}"));
        }

        SelectedChapterOption = ChapterOptions.FirstOrDefault(option => option.Id == selectedChapterId)
            ?? ChapterOptions[0];

        RefreshSceneOptions();
    }

    [RelayCommand]
    private void AddLineLink()
    {
        string? sceneId = SelectedSceneOption?.Id;
        bool unassignedScene = string.IsNullOrWhiteSpace(sceneId) ||
                               sceneId == OptionIds.Unassigned;
        bool unassignedChapter = SelectedChapterOption?.Id == OptionIds.Unassigned;

        SceneInfo? scene = unassignedScene
            ? null
            : _sceneData[sceneId!];

        if (!unassignedScene && scene is null)
        {
            return;
        }

        ChapterInfo? chapter = scene?.ChapterUid is long chapterUid
            ? _chapterData.Items.FirstOrDefault(item => item.Uid == chapterUid)
            : null;

        LineInfo[] lines = _lineData.Items
            .Where(line =>
                unassignedChapter
                    ? line.ChapterUid is null
                    : scene is null || line.SceneUid == scene.Uid)
            .OrderBy(line => line.Id)
            .Take(2)
            .ToArray();

        if (lines.Length < 2)
        {
            return;
        }

        LineLinkInfo lineLink = new()
        {
            Uid = UidGenerator.CreateUid(),
            ChapterUid = chapter?.Uid,
            SceneUid = scene?.Uid,
            FromLine = lines[0].Uid,
            ToLine = lines[1].Uid,
            Seq = NextSeq(lines[0].Uid),
            Label = string.Empty,
            Note = string.Empty
        };

        _lineLinkDataService.AddLineLink(lineLink); // TODO：加入保存功能后，移出

        _lineLinkData.Add(lineLink);

        LineLinkTableRow row = new(lineLink);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    [RelayCommand]
    private void DeleteLineLink()
    {
        LineLinkTableRow? selected = SelectedRow;

        if (selected is null)
        {
            return;
        }

        LineLinkInfo? lineLink = _lineLinkData.Items
            .FirstOrDefault(item => item.Uid == selected.Uid);

        if (lineLink is null)
        {
            return;
        }

        int index = Rows.IndexOf(selected);

        _lineLinkDataService.DeleteLineLink(lineLink);
        _lineLinkData.Remove(lineLink);
        Rows.RemoveAt(index);

        SelectedRowIndex = Rows.Count == 0
            ? -1
            : Math.Min(index, Rows.Count - 1);
    }

    private void OnProjectOpened()
    {
        RefreshChapterOptions();
    }

    private void OnProjectClosed()
    {
        SelectedRow = null;
        SelectedRowIndex = -1;
        Rows.Clear();
        ChapterOptions.Clear();
        SceneOptions.Clear();
        SelectedChapterOption = null;
        SelectedSceneOption = null;
    }

    private void RefreshSceneOptions()
    {
        string? selectedSceneId = SelectedSceneOption?.Id;
        string? chapterId = SelectedChapterOption?.Id;
        bool unassignedChapter = chapterId == OptionIds.Unassigned;

        ChapterInfo? chapter = string.IsNullOrWhiteSpace(chapterId) || unassignedChapter
            ? null
            : _chapterData[chapterId];

        SceneOptions.Clear();
        SceneOptions.Add(new StringOption(null, "全部场景"));
        SceneOptions.Add(new StringOption(OptionIds.Unassigned, "未归档场景"));

        for (int i = 0; i < _sceneData.Count; i++)
        {
            SceneInfo scene = _sceneData[i];

            if (unassignedChapter && scene.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && scene.ChapterUid != chapter.Uid)
            {
                continue;
            }

            SceneOptions.Add(new StringOption(scene.Id, $"{scene.Id} {scene.Title}"));
        }

        SelectedSceneOption = SceneOptions.FirstOrDefault(option => option.Id == selectedSceneId)
            ?? SceneOptions[0];

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string? chapterId = SelectedChapterOption?.Id;
        string? sceneId = SelectedSceneOption?.Id;
        bool unassignedChapter = chapterId == OptionIds.Unassigned;
        bool unassignedScene = sceneId == OptionIds.Unassigned;

        ChapterInfo? chapter = string.IsNullOrWhiteSpace(chapterId) || unassignedChapter
            ? null
            : _chapterData[chapterId];
        SceneInfo? scene = string.IsNullOrWhiteSpace(sceneId) || unassignedScene
            ? null
            : _sceneData[sceneId];

        SelectedRow = null;
        SelectedRowIndex = -1;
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

    private int NextSeq(long fromLineUid)
    {
        int maxSeq = 0;

        for (int i = 0; i < _lineLinkData.Count; i++)
        {
            LineLinkInfo lineLink = _lineLinkData[i];

            if (lineLink.FromLine == fromLineUid)
            {
                maxSeq = Math.Max(maxSeq, lineLink.Seq);
            }
        }

        return maxSeq + 1;
    }

    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        RefreshSceneOptions();
    }

    partial void OnSelectedSceneOptionChanged(StringOption? value)
    {
        ApplyFilter();
    }
}
