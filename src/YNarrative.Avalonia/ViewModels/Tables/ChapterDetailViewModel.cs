using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示当前选中章节详情的 ViewModel，编辑章节信息时使用。
/// </summary>
public partial class ChapterDetailViewModel : ViewModelBase
{
    private readonly ChapterTableViewModel _chapterTable;
    
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    
    private readonly ChapterDataService _chapterDataService;
    private readonly ConsoleService _consoleService;
    
    public ChapterDetailViewModel(
        ChapterTableViewModel chapterTable, 
        ProjectSessionService projectSessionService, 
        ChapterDataService chapterDataService, 
        ConsoleService consoleService)
    {
        _chapterTable = chapterTable;
        _chapterTable.PropertyChanged += OnChapterTablePropertyChanged;
        
        _chapterData = projectSessionService.ChapterData;
        
        _chapterDataService = chapterDataService;
        _consoleService = consoleService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public ChapterTableRow? SelectedRow => _chapterTable.SelectedRow;
    public bool HasSelectedRow => _chapterTable.HasSelectedRow;
    
    public Status[] StatusOptions { get; } = Enum.GetValues<Status>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Status ChapterStatus { get; set; } = Status.Draft;
    
    public string CreatedAt => SelectedRow?.CreatedAt ?? string.Empty;
    
    public string UpdatedAt => SelectedRow?.UpdatedAt ?? string.Empty;
    
    // ================================================================================
    // 命令
    // ================================================================================
    
    /// <summary>
    /// 保存选中章节的编辑内容。
    /// </summary>
    /// <remarks>
    /// 保存至项目数据库成功后，更新章节数据和选中章节的显示内容。
    /// </remarks>
    [RelayCommand]
    private void Save()
    {
        if (!HasSelectedRow) return;
        
        ChapterInfo chapter = _chapterData[SelectedRow!.Id];

        try
        {
            string oldId = chapter.Id;
            
            chapter.Id = Id.Trim();
            chapter.Title = Title.Trim();
            chapter.Description = Description.Trim();
            chapter.Note = Note.Trim();
            chapter.Status = ChapterStatus;
            chapter.UpdatedAt = DateTimeOffset.UtcNow;
            
            OnPropertyChanged(nameof(UpdatedAt));
            
            // TODO：这里存在一个问题：若数据库更新报错，但章节数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _chapterDataService.UpdateChapter(chapter); // TODO：加入保存功能后，移出
            
            _chapterData.UpdateKey(chapter, oldId);
            SelectedRow.Update(chapter);
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================
    
    /// <summary>
    /// 当章节表格的属性发生变化时触发。
    /// </summary>
    private void OnChapterTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChapterTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));
            OnPropertyChanged(nameof(CreatedAt));
            OnPropertyChanged(nameof(UpdatedAt));
            
            LoadFromSelection();
        }
    }
    
    /// <summary>
    /// 根据当前选中的章节表格行加载章节详情。
    /// </summary>
    private void LoadFromSelection()
    {
        ChapterTableRow? selected = SelectedRow;
        if (selected is null) return;

        Id = selected.Id;
        Title = selected.Title;
        Description = selected.Description;
        Note = selected.Note;
        ChapterStatus = selected.Status;
    }
}