using System;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示 <c>chapters</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="ChapterInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class ChapterTableRow : ObservableObject
{
    [ObservableProperty]
    public partial long Uid { get; set; }
    
    [ObservableProperty]
    public partial string Id { get; set; }
    
    [ObservableProperty]
    public partial string Title { get; set; }
    
    [ObservableProperty]
    public partial string Description { get; set; }
    
    [ObservableProperty]
    public partial string Note { get; set; }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial Status Status { get; set; }
    
    public string StatusText => Status.ToDisplayName();
    
    [ObservableProperty]
    public partial string CreatedAt { get; set; }
    
    [ObservableProperty]
    public partial string UpdatedAt { get; set; }
    
    /// <summary>
    /// 使用章节数据初始化表格行。
    /// </summary>
    /// <param name="chapter">章节数据。</param>
    public ChapterTableRow(ChapterInfo chapter)
    {
        Uid = chapter.Uid;
        CreatedAt = chapter.CreatedAt.ToDisplayText();
        Update(chapter);
    }
    
    /// <summary>
    /// 使用最新的章节数据更新当前行。
    /// </summary>
    /// <param name="chapter">最新的章节数据。</param>
    public void Update(ChapterInfo chapter)
    {
        Id = chapter.Id;
        Title = chapter.Title;
        Description = chapter.Description;
        Note = chapter.Note;
        Status = chapter.Status;
        UpdatedAt = chapter.UpdatedAt.ToDisplayText();
    }
}

/// <summary>
/// 表示 <c>chapters</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class ChapterTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly ChapterDataService _chapterDataService;
    private readonly ConsoleService _consoleService;
    
    public ChapterTableViewModel(
        ProjectSessionService projectSessionService, 
        ChapterDataService chapterDataService, 
        ConsoleService consoleService)
    {
        _chapterData = projectSessionService.ChapterData;
        
        _projectSessionService = projectSessionService;
        _chapterDataService = chapterDataService;
        _consoleService = consoleService;
        
        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public ObservableCollection<ChapterTableRow> Rows { get; } = new();
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial ChapterTableRow? SelectedRow { get; set; }
    
    [ObservableProperty]
    public partial int SelectedRowIndex { get; set; } = -1;
    
    public bool HasSelectedRow => SelectedRow is not null;
    
    // ================================================================================
    // 命令
    // ================================================================================
    
    /// <summary>
    /// 添加新章节。
    /// </summary>
    /// <remarks>
    /// 自动生成 <c>Uid</c> 和 <c>ch*</c> 格式的业务 ID，
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.ChapterData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddChapter()
    {
        ChapterInfo chapter = new()
        {
            Uid = UidGenerator.CreateUid(),
            Id = NextChapterId(),
            Title = "新章节",
            Description = string.Empty,
            Note = string.Empty,
            Status = Status.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            _chapterDataService.AddChapter(chapter); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加章节失败: {e.Message}");
            return;
        }
        
        _chapterData.Add(chapter);
        ChapterTableRow row = new(chapter);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }
    
    /// <summary>
    /// 删除当前选中的章节。
    /// </summary>
    /// <remarks>
    /// 删除顺序为数据库、上下文、表格行。
    /// 删除后优先选中原位置的行，如果删除的是最后一行，则选中前一行。
    /// </remarks>
    [RelayCommand]
    private void DeleteChapter()
    {
        ChapterTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        ChapterInfo chapter = _chapterData[selected.Id];

        try
        {
            _chapterDataService.DeleteChapter(chapter); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除章节失败: {e.Message}");
            return;
        }
        
        _chapterData.Remove(chapter);
        int index = SelectedRowIndex;
        Rows.RemoveAt(SelectedRowIndex); // 删除后会自动将 SelectedRowIndex 设置为 -1
        
        // 如果删除的是最后一行，则选中前一行，否则选中当前行
        SelectedRowIndex = Rows.Count == 0 ? -1 : Math.Min(index, Rows.Count - 1);
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================
    
    /// <summary>
    /// 项目打开后加载章节数据并重建显示表格行。
    /// </summary>
    private void OnProjectOpened()
    {
        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo chapter = _chapterData[i];
            if (chapter.Uid == long.MaxValue) continue; // 忽略占位章节
            Rows.Add(new ChapterTableRow(chapter));
        }
    }
    
    /// <summary>
    /// 项目关闭后重置选中行，并清空显示章节表格。
    /// </summary>
    private void OnProjectClosed()
    {
        SelectedRowIndex = -1;
        Rows.Clear();
    }
    
    /// <summary>
    /// 生成下一个章节业务 ID。
    /// </summary>
    /// <returns>形如 <c>ch01</c> 的下一个章节业务 ID。</returns>
    private string NextChapterId()
    {
        int maxNumber = 0;

        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo row = _chapterData[i];
            if (!row.Id.StartsWith("ch", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (int.TryParse(row.Id.AsSpan(2), out int number))
            {
                maxNumber = Math.Max(maxNumber, number);
            }
        }

        return $"ch{maxNumber + 1:00}"; // 两位
    }
}