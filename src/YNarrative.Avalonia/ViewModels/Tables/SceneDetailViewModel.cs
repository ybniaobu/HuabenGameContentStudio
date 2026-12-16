using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示当前选中场景详情的 ViewModel，编辑场景信息时使用。
/// </summary>
public partial class SceneDetailViewModel : ViewModelBase
{
    private readonly SceneTableViewModel _sceneTable;
    
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<LineInfo> _lineData;
    
    private readonly SceneDataService _sceneDataService;
    private readonly ConsoleService _consoleService;
    
    public SceneDetailViewModel(
        SceneTableViewModel sceneTable,
        ProjectSessionService projectSessionService,
        SceneDataService sceneDataService,
        ConsoleService consoleService)
    {
        _sceneTable = sceneTable;
        _sceneTable.PropertyChanged += OnSceneTablePropertyChanged;

        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        
        _sceneDataService = sceneDataService;
        _consoleService = consoleService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public SceneTableRow? SelectedRow => _sceneTable.SelectedRow;
    public bool HasSelectedRow => _sceneTable.HasSelectedRow;
    
    public ObservableCollection<StringOption> ChapterOptions { get; } = new();

    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }
    
    public SceneType[] TypeOptions { get; } = Enum.GetValues<SceneType>();
    public Status[] StatusOptions { get; } = Enum.GetValues<Status>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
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
    public partial SceneType SceneTypeOption { get; set; } = SceneType.Main;
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Color { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial float PosX { get; set; }
    
    [ObservableProperty]
    public partial float PosY { get; set; }
    
    [ObservableProperty]
    public partial Status StatusOption { get; set; } = Status.Draft;
    
    public string CreatedAt => SelectedRow?.CreatedAt ?? string.Empty;
    
    public string UpdatedAt => SelectedRow?.UpdatedAt ?? string.Empty;
    
    // ================================================================================
    // 命令
    // ================================================================================

    /// <summary>
    /// 保存当前选中场景的编辑内容。
    /// </summary>
    /// <remarks>
    /// 保存至项目数据库成功后，更新场景数据和选中场景的显示内容。
    /// </remarks>
    [RelayCommand]
    private void Save()
    {
        if (!HasSelectedRow) return;

        SceneInfo scene = _sceneData[SelectedRow!.Id];

        try
        {
            string oldId = scene.Id;

            scene.Id = Id.Trim();
            string chapterId = ChapterId.Trim();
            bool isChapterAssigned = !string.IsNullOrEmpty(chapterId);
            scene.ChapterUid = isChapterAssigned ? _chapterData[chapterId].Uid : null;
            scene.ChapterId = chapterId;
            string entryLineId = EntryLineId.Trim();
            bool isEntryLineAssigned = !string.IsNullOrEmpty(entryLineId);
            scene.EntryLineUid = isEntryLineAssigned ? _lineData[entryLineId].Uid : null;
            scene.EntryLineId = entryLineId;
            scene.Title = Title.Trim();
            scene.Type = SceneTypeOption;
            scene.Description = Description.Trim();
            scene.Note = Note.Trim();
            scene.Color = Color.Trim();
            scene.PosX = PosX;
            scene.PosY = PosY;
            scene.Status = StatusOption;
            scene.UpdatedAt = DateTimeOffset.UtcNow;
            
            OnPropertyChanged(nameof(UpdatedAt));

            // TODO：这里存在一个问题：若数据库更新报错，但场景数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _sceneDataService.UpdateScene(scene); // TODO：加入保存功能后，移出
            
            _sceneData.UpdateKey(scene, oldId);
            SelectedRow.Update(scene);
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
    /// 处理场景表格选中行变化。
    /// </summary>
    private void OnSceneTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SceneTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));
            OnPropertyChanged(nameof(CreatedAt));
            OnPropertyChanged(nameof(UpdatedAt));

            LoadFromSelection();
        }
    }
    
    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        if (value is null) return;
        
        if (value.Id == OptionIds.Unassigned)
        {
            ChapterId = string.Empty;
            ChapterUid = null;
        }
        else
        {
            ChapterInfo chapter = _chapterData[value.Id];
            ChapterId = chapter.Id;
            ChapterUid = chapter.Uid;
        }
    }

    /// <summary>
    /// 将当前选中行的数据加载到编辑字段。
    /// </summary>
    private void LoadFromSelection()
    {
        SceneTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        Id = selected.Id;
        ChapterUid = selected.ChapterUid;
        ChapterId = selected.ChapterId;
        EntryLineUid = selected.EntryLineUid;
        EntryLineId = selected.EntryLineId;
        Title = selected.Title;
        SceneTypeOption = selected.Type;
        Description = selected.Description;
        Note = selected.Note;
        Color = selected.Color;
        PosX = selected.PosX;
        PosY = selected.PosY;
        StatusOption = selected.Status;
        
        RefreshChapterOptions(selected.ChapterUid); // TODO: 这里不太对，每次选中行变化都刷新章节选项，可能会导致性能问题。后续可以考虑优化。
        // 理论上应该章节选项只在章节数据变化时刷新，而不是每次选中行变化时刷新。
        // 选中行变化时，只更新章节选项为当前章节即可。
    }

    private void RefreshChapterOptions(long? chapterUid)
    {
        ChapterOptions.Clear();
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档"));

        for (int i = 0; i < _chapterData.Count; i++)
        {
            ChapterInfo chapter = _chapterData[i];
            ChapterOptions.Add(new StringOption(chapter.Id, 
                $"{BusinessIdFormatter.GetChapterName(chapter.Id)} {chapter.Title}"));
        }

        string selectedId = chapterUid is null ? OptionIds.Unassigned : _chapterData[chapterUid.Value].Id;
        
        SelectedChapterOption = ChapterOptions.FirstOrDefault(
            option => option.Id == selectedId) ?? ChapterOptions[0];
    }
}
