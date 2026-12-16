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
/// 表示 <c>scenes</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="SceneInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class SceneTableRow : ObservableObject
{
    public long Uid { get; }
    
    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? ChapterUid { get; set; }
    
    [ObservableProperty]
    public partial string ChapterId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? EntryLineUid { get; set; }
    
    [ObservableProperty]
    public partial string EntryLineId { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypeText))]
    public partial SceneType Type { get; set; } = SceneType.Main;
    
    public string TypeText => Type.ToDisplayName();
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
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
    public partial Status Status { get; set; } = Status.Draft;
    
    public string StatusText => Status.ToDisplayName();
    
    [ObservableProperty]
    public partial string CreatedAt { get; set; }
    
    [ObservableProperty]
    public partial string UpdatedAt { get; set; }

    /// <summary>
    /// 使用场景数据初始化表格行。
    /// </summary>
    /// <param name="scene">场景数据。</param>
    public SceneTableRow(SceneInfo scene)
    {
        Uid = scene.Uid;
        CreatedAt = scene.CreatedAt.ToDisplayText();
        Update(scene);
    }

    /// <summary>
    /// 使用最新的场景数据更新当前行。
    /// </summary>
    /// <param name="scene">最新的场景数据。</param>
    public void Update(SceneInfo scene)
    {
        Id = scene.Id;
        ChapterUid = scene.ChapterUid;
        ChapterId = scene.ChapterId;
        EntryLineUid = scene.EntryLineUid;
        EntryLineId = scene.EntryLineId;
        Title = scene.Title;
        Type = scene.Type;
        Description = scene.Description;
        Note = scene.Note;
        Color = scene.Color;
        PosX = scene.PosX;
        PosY = scene.PosY;
        Status = scene.Status;
        UpdatedAt = scene.UpdatedAt.ToDisplayText();
    }
}

/// <summary>
/// 表示 <c>scenes</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class SceneTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<LineInfo> _lineData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly SceneDataService _sceneDataService;
    private readonly ConsoleService _consoleService;
    
    public SceneTableViewModel(
        ProjectSessionService projectSessionService,
        SceneDataService sceneDataService,
        ConsoleService consoleService)
    {
        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        
        _projectSessionService = projectSessionService;
        _sceneDataService = sceneDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public ObservableCollection<SceneTableRow> Rows { get; } = new();
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial SceneTableRow? SelectedRow { get; set; }
    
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
    /// 添加新场景。
    /// </summary>
    /// <remarks>
    /// 选中章节时自动生成 <c>ch*_s*</c> 格式的业务 ID，全部或未归档时生成 <c>ch00_s*</c>。
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.SceneData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddScene()
    {
        if (SelectedChapterOption is null) return;
        
        string chapterId = SelectedChapterOption.Id;
        bool unassigned = chapterId == OptionIds.Unassigned || chapterId == OptionIds.All;
        ChapterInfo? chapter = unassigned ? null : _chapterData[chapterId];

        SceneInfo scene = new()
        {
            Id = NextSceneId(chapter?.Id),
            Uid = UidGenerator.CreateUid(),
            ChapterUid = chapter?.Uid,
            ChapterId = chapter?.Id ?? string.Empty,
            EntryLineUid = null,
            EntryLineId = string.Empty,
            Title = "新场景",
            Type = SceneType.Main,
            Description = string.Empty,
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
            _sceneDataService.AddScene(scene); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加场景失败: {e.Message}");
            return;
        }

        _sceneData.Add(scene);
        SceneTableRow row = new(scene);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    /// <summary>
    /// 删除当前选中的场景。
    /// </summary>
    /// <remarks>
    /// 删除顺序为数据库、上下文、表格行。
    /// 删除后优先选中原位置的行，如果删除的是最后一行，则选中前一行。
    /// </remarks>
    [RelayCommand]
    private void DeleteScene()
    {
        SceneTableRow? selected = SelectedRow;
        if (selected is null) return;

        SceneInfo scene = _sceneData[selected.Id];
        
        try
        {
            _sceneDataService.DeleteScene(scene); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除场景失败: {e.Message}");
            return;
        }
        
        _sceneData.Remove(scene);
        int index = SelectedRowIndex;
        Rows.RemoveAt(SelectedRowIndex); // 删除后会自动将 SelectedRowIndex 设置为 -1
        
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
        ChapterOptions.Add(new StringOption(OptionIds.All, "全部场景"));
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档场景"));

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
    /// 按当前章节选项重建场景表格行。
    /// </summary>
    /// <remarks>
    /// TODO: 每次选中的章节选项变化时都是清除所有行后重新添加，未来实现虚拟化时同时优化。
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

            Rows.Add(new SceneTableRow(scene));
        }
    }

    /// <summary>
    /// 生成下一个场景业务 ID。
    /// </summary>
    /// <param name="chapterId">所属章节 ID。</param>
    /// <returns>形如 <c>ch01_s0001</c> 的场景业务 ID。</returns>
    private string NextSceneId(string? chapterId)
    {
        bool unassigned = string.IsNullOrWhiteSpace(chapterId);
        string prefix = unassigned ? "ch00_s" : $"{chapterId}_s";
        int maxNumber = 0;

        for (int i = 0; i < _sceneData.Count; i++)
        {
            SceneInfo scene = _sceneData[i];
            if (!scene.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (int.TryParse(scene.Id.AsSpan(6), out int number))
            {
                maxNumber = Math.Max(maxNumber, number);
            }
        }

        return $"{prefix}{maxNumber + 1:0000}"; // 四位
    }
}
