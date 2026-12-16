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
/// 表示 <c>scenes_links</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="SceneLinkInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class SceneLinkTableRow : ObservableObject
{
    public long Uid { get; }
    
    [ObservableProperty]
    public partial long? ChapterUid { get; set; }
    
    [ObservableProperty]
    public partial string ChapterId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? FromSceneUid { get; set; }
    
    [ObservableProperty]
    public partial string FromSceneId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? ToSceneUid { get; set; }
    
    [ObservableProperty]
    public partial string ToSceneId { get; set; } = string.Empty;
    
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
    /// 使用场景连线数据初始化表格行。
    /// </summary>
    /// <param name="sceneLink">场景连线。</param>
    public SceneLinkTableRow(SceneLinkInfo sceneLink)
    {
        Uid = sceneLink.Uid;
        Update(sceneLink);
    }

    /// <summary>
    /// 使用最新的场景连线数据更新当前行。
    /// </summary>
    /// <param name="sceneLink">最新的场景连线。</param>
    public void Update(SceneLinkInfo sceneLink)
    {
        ChapterUid = sceneLink.ChapterUid;
        ChapterId = sceneLink.ChapterId;
        FromSceneUid = sceneLink.FromSceneUid;
        FromSceneId = sceneLink.FromSceneId;
        ToSceneUid = sceneLink.ToSceneUid;
        ToSceneId = sceneLink.ToSceneId;
        Label = sceneLink.Label;
        Note = sceneLink.Note;
        Color = sceneLink.Color;
        Style = sceneLink.Style;
    }
}

/// <summary>
/// 表示 <c>scene_links</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class SceneLinkTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly UidTableData<SceneLinkInfo> _sceneLinkData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly SceneLinkDataService _sceneLinkDataService;
    private readonly ConsoleService _consoleService;
    
    public SceneLinkTableViewModel(
        ProjectSessionService projectSessionService,
        SceneLinkDataService sceneLinkDataService,
        ConsoleService consoleService)
    {
        _chapterData = projectSessionService.ChapterData;
        _sceneLinkData = projectSessionService.SceneLinkData;
        
        _projectSessionService = projectSessionService;
        _sceneLinkDataService = sceneLinkDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public ObservableCollection<SceneLinkTableRow> Rows { get; } = new();
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial SceneLinkTableRow? SelectedRow { get; set; }
    
    [ObservableProperty]
    public partial int SelectedRowIndex { get; set; } = -1;
    
    public bool HasSelectedRow => SelectedRow is not null;
    
    public ObservableCollection<StringOption> ChapterOptions { get; } = new();
    
    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }
    
    // ================================================================================
    // 命令
    // ================================================================================
    
    /// <summary>
    /// 添加新场景连线。
    /// </summary>
    /// <remarks>
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.SceneLinkData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddSceneLink()
    {
        if (SelectedChapterOption is null) return;
        
        string chapterId = SelectedChapterOption.Id;
        bool unassigned = chapterId == OptionIds.Unassigned || chapterId == OptionIds.All;
        ChapterInfo? chapter = unassigned ? null : _chapterData[chapterId];

        SceneLinkInfo sceneLink = new()
        {
            Uid = UidGenerator.CreateUid(),
            ChapterUid = chapter?.Uid,
            ChapterId = chapter?.Id ?? string.Empty,
            FromSceneUid = null,
            FromSceneId = string.Empty,
            ToSceneUid = null,
            ToSceneId = string.Empty,
            Label = string.Empty,
            Note = string.Empty,
            Color = string.Empty,
            Style = LinkStyle.Solid
        };
        
        try
        {
            _sceneLinkDataService.AddSceneLink(sceneLink); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加场景连线失败: {e.Message}");
            return;
        }

        _sceneLinkData.Add(sceneLink);
        SceneLinkTableRow row = new(sceneLink);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    /// <summary>
    /// 删除当前选中的场景连线。
    /// </summary>
    /// <remarks>
    /// 删除顺序为数据库、上下文、表格行。
    /// 删除后优先选中原位置的行，如果删除的是最后一行，则选中前一行。
    /// </remarks>
    [RelayCommand]
    private void DeleteSceneLink()
    {
        SceneLinkTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        SceneLinkInfo sceneLink = _sceneLinkData[selected.Uid];
        
        try
        {
            _sceneLinkDataService.DeleteSceneLink(sceneLink); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除场景连线失败: {e.Message}");
            return;
        }
        
        _sceneLinkData.Remove(sceneLink);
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
        ChapterOptions.Clear();
    }
    
    /// <summary>
    /// 当选中的章节选项改变时刷新表格。
    /// </summary>
    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        ApplyFilter();
    }

    /// <summary>
    /// 重新生成章节选项并保留当前选中的章节。
    /// </summary>
    public void RefreshChapterOptions()
    {
        ChapterOptions.Clear();
        ChapterOptions.Add(new StringOption(OptionIds.All, "全部场景连线"));
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档场景连线"));

        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo chapter = _chapterData[i];
            ChapterOptions.Add(new StringOption(chapter.Id, 
                $"{BusinessIdFormatter.GetChapterName(chapter.Id)} {chapter.Title}"));
        }

        string? selectedChapterId = SelectedChapterOption?.Id;
        SelectedChapterOption = ChapterOptions.FirstOrDefault(option => option.Id == selectedChapterId)
                                ?? ChapterOptions[0];

        ApplyFilter();
    }

    /// <summary>
    /// 按当前章节选项重建连线表格行。
    /// </summary>
    /// <remarks>
    /// TODO: 每次筛选变化时都是清除所有行后重新添加，未来实现虚拟化时同时优化。
    /// </remarks>
    private void ApplyFilter()
    {
        if (SelectedChapterOption is null) return;
        
        string chapterId = SelectedChapterOption.Id;
        bool unassigned = chapterId == OptionIds.Unassigned;
        bool all = chapterId == OptionIds.All;
        ChapterInfo? chapter = unassigned || all ? null : _chapterData[chapterId];
        
        SelectedRow = null;
        Rows.Clear();

        for (int i = 0; i < _sceneLinkData.Count; i++)
        {
            SceneLinkInfo sceneLink = _sceneLinkData[i];

            if (unassigned && sceneLink.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && sceneLink.ChapterUid != chapter.Uid)
            {
                continue;
            }

            Rows.Add(new SceneLinkTableRow(sceneLink));
        }
    }
}
