using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示当前选中台词连线详情的 ViewModel，编辑连线台词信息时使用。
/// </summary>
public partial class LineLinkDetailViewModel : ViewModelBase
{
    private readonly LineLinkTableViewModel _lineLinkTable;
    
    private readonly KeyedTableData<ChapterInfo> _chapterData;
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<LineInfo> _lineData;
    private readonly UidTableData<LineLinkInfo> _lineLinkData;
    
    private readonly LineLinkDataService _lineLinkDataService;
    private readonly ConsoleService _consoleService;

    public LineLinkDetailViewModel(
        LineLinkTableViewModel lineLinkTable,
        ProjectSessionService projectSessionService,
        LineLinkDataService lineLinkDataService,
        ConsoleService consoleService)
    {
        _lineLinkTable = lineLinkTable;
        _lineLinkTable.PropertyChanged += OnLineLinkTablePropertyChanged;
        
        _chapterData = projectSessionService.ChapterData;
        _sceneData = projectSessionService.SceneData;
        _lineData = projectSessionService.LineData;
        _lineLinkData = projectSessionService.LineLinkData;
        
        _lineLinkDataService = lineLinkDataService;
        _consoleService = consoleService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================

    public LineLinkTableRow? SelectedRow => _lineLinkTable.SelectedRow;
    public bool HasSelectedRow => _lineLinkTable.HasSelectedRow;
    
    public LinkStyle[] StyleOptions { get; } = Enum.GetValues<LinkStyle>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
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
    public partial int Seq { get; set; } = 1;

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
        LineLinkInfo lineLink = _lineLinkData[SelectedRow!.Uid];

        try
        {
            string chapterId = ChapterId.Trim();
            bool isChapterAssigned = !string.IsNullOrEmpty(chapterId);
            lineLink.ChapterUid = isChapterAssigned ? _chapterData[chapterId].Uid : null;
            lineLink.ChapterId = chapterId;
            string sceneId = SceneId.Trim();
            bool isSceneAssigned = !string.IsNullOrEmpty(sceneId);
            lineLink.SceneUid = isSceneAssigned ? _sceneData[sceneId].Uid : null;
            lineLink.SceneId = sceneId;
            string fromLineId = FromLineId.Trim();
            bool isFromLineAssigned = !string.IsNullOrEmpty(fromLineId);
            lineLink.FromLineUid = isFromLineAssigned ? _lineData[fromLineId].Uid : null;
            lineLink.FromLineId = fromLineId;
            string toLineId = ToLineId.Trim();
            bool isToLineAssigned = !string.IsNullOrEmpty(toLineId);
            lineLink.ToLineUid = isToLineAssigned ? _lineData[toLineId].Uid : null;
            lineLink.ToLineId = toLineId;
            lineLink.Seq = Seq;
            lineLink.Label = Label.Trim();
            lineLink.Note = Note.Trim();
            lineLink.Color = Color.Trim();
            lineLink.Style = StyleOption;

            // TODO：这里存在一个问题：若数据库更新报错，但场景数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _lineLinkDataService.UpdateLineLink(lineLink); // TODO：加入保存功能后，移出
            
            SelectedRow.Update(lineLink);
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================

    private void OnLineLinkTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LineLinkTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));

            LoadFromSelection();
        }
    }

    private void LoadFromSelection()
    {
        LineLinkTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        ChapterUid = selected.ChapterUid;
        ChapterId = selected.ChapterId;
        SceneUid = selected.SceneUid;
        SceneId = selected.SceneId;
        FromLineUid = selected.FromLineUid;
        FromLineId = selected.FromLineId;
        ToLineUid = selected.ToLineUid;
        ToLineId = selected.ToLineId;
        Seq = selected.Seq;
        Label = selected.Label;
        Note = selected.Note;
        Color = selected.Color;
        StyleOption = selected.Style;
    }
}
