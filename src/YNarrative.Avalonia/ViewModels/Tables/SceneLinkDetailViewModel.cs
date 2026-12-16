using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示当前选中场景连线详情的 ViewModel，编辑连线场景信息时使用。
/// </summary>
public partial class SceneLinkDetailViewModel : ViewModelBase
{
    private readonly SceneLinkTableViewModel _sceneLinkTable;
    
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly UidTableData<SceneLinkInfo> _sceneLinkData;
    
    private readonly SceneLinkDataService _sceneLinkDataService;
    private readonly ConsoleService _consoleService;
    
    public SceneLinkDetailViewModel(
        SceneLinkTableViewModel sceneLinkTable,
        ProjectSessionService projectSessionService,
        SceneLinkDataService sceneLinkDataService,
        ConsoleService consoleService)
    {
        _sceneLinkTable = sceneLinkTable;
        _sceneLinkTable.PropertyChanged += OnSceneLinkTablePropertyChanged;

        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _sceneLinkData = projectSessionService.SceneLinkData;
        
        _sceneLinkDataService = sceneLinkDataService;
        _consoleService = consoleService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public SceneLinkTableRow? SelectedRow => _sceneLinkTable.SelectedRow;
    public bool HasSelectedRow => _sceneLinkTable.HasSelectedRow;
    
    public LinkStyle[] StyleOptions { get; } = Enum.GetValues<LinkStyle>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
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
    public partial LinkStyle StyleOption { get; set; } = LinkStyle.Solid;
    
    // ================================================================================
    // 命令
    // ================================================================================
    
    [RelayCommand]
    private void Save()
    {
        if (!HasSelectedRow) return;

        SceneLinkInfo sceneLink = _sceneLinkData[SelectedRow!.Uid];
        
        try
        {
            string chapterId = ChapterId.Trim();
            bool isChapterAssigned = !string.IsNullOrEmpty(chapterId);
            sceneLink.ChapterUid = isChapterAssigned ? _chapterData[chapterId].Uid : null;
            sceneLink.ChapterId = chapterId;
            string fromSceneId = FromSceneId.Trim();
            bool isFromSceneAssigned = !string.IsNullOrEmpty(fromSceneId);
            sceneLink.FromSceneUid = isFromSceneAssigned ? _sceneData[fromSceneId].Uid : null;
            sceneLink.FromSceneId = fromSceneId;
            string toSceneId = ToSceneId.Trim();
            bool isToSceneAssigned = !string.IsNullOrEmpty(toSceneId);
            sceneLink.ToSceneUid = isToSceneAssigned ? _sceneData[toSceneId].Uid : null;
            sceneLink.ToSceneId = toSceneId;
            sceneLink.Label = Label.Trim();
            sceneLink.Note = Note.Trim();
            sceneLink.Color = Color.Trim();
            sceneLink.Style = StyleOption;

            // TODO：这里存在一个问题：若数据库更新报错，但场景数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _sceneLinkDataService.UpdateSceneLink(sceneLink); // TODO：加入保存功能后，移出
            
            SelectedRow.Update(sceneLink);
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
    /// 处理场景连线表格选中行变化。
    /// </summary>
    private void OnSceneLinkTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SceneLinkTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));

            LoadFromSelection();
        }
    }

    /// <summary>
    /// 将当前选中行的数据加载到编辑字段。
    /// </summary>
    private void LoadFromSelection()
    {
        SceneLinkTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        ChapterUid = selected.ChapterUid;
        ChapterId = selected.ChapterId;
        FromSceneUid = selected.FromSceneUid;
        FromSceneId = selected.FromSceneId;
        ToSceneUid = selected.ToSceneUid;
        ToSceneId = selected.ToSceneId;
        Label = selected.Label;
        Note = selected.Note;
        Color = selected.Color;
        StyleOption = selected.Style;
    }
}
