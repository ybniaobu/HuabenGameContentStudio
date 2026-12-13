using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

public partial class LineDetailViewModel : ViewModelBase
{
    private readonly LineTableViewModel _lineTable;
    
    private readonly KeyedTableData<SceneInfo> _sceneData;
    private readonly KeyedTableData<CharacterInfo> _characterData;
    private readonly KeyedTableData<LineInfo> _lineData;
    
    private readonly LineDataService _lineDataService;
    private readonly LogService _logService;

    public LineDetailViewModel(
        LineTableViewModel lineTable,
        ProjectSessionService projectSessionService,
        LineDataService lineDataService,
        LogService logService)
    {
        _lineTable = lineTable;
        _lineTable.PropertyChanged += OnLineTablePropertyChanged;
        
        _sceneData = projectSessionService.SceneData;
        _characterData = projectSessionService.CharacterData;
        _lineData = projectSessionService.LineData;
        
        _lineDataService = lineDataService;
        _logService = logService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================

    public LineTableRow? SelectedRow => _lineTable.SelectedRow;
    public bool HasSelectedRow => _lineTable.HasSelectedRow;

    public LineDisplayType[] DisplayTypeOptions { get; } = Enum.GetValues<LineDisplayType>();
    public LineFlowType[] FlowTypeOptions { get; } = Enum.GetValues<LineFlowType>();
    public Status[] StatusOptions { get; } = Enum.GetValues<Status>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial long? ChapterUid { get; set; }
    
    [ObservableProperty]
    public partial long? SceneUid { get; set; }
    
    [ObservableProperty]
    public partial long? CharacterUid { get; set; }

    [ObservableProperty]
    public partial LineDisplayType DisplayTypeOption { get; set; } = LineDisplayType.Common;

    [ObservableProperty]
    public partial LineFlowType FlowTypeOption { get; set; } = LineFlowType.Next;
    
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
    public partial float PosX { get; set; }

    [ObservableProperty]
    public partial float PosY { get; set; }

    [ObservableProperty]
    public partial Status StatusOption { get; set; } = Status.Draft;
    
    // ================================================================================
    // 命令
    // ================================================================================

    /// <summary>
    /// 保存当前选中台词的编辑内容。
    /// </summary>
    /// <remarks>
    /// 保存至项目数据库成功后，更新台词数据和选中台词的显示内容。
    /// </remarks>
    [RelayCommand]
    private void Save()
    {
        if (!HasSelectedRow) return;

        LineInfo line = _lineData[SelectedRow!.Id];

        try
        {
            string oldId = line.Id;
            
            line.Id = Id.Trim();
            line.ChapterUid = ChapterUid;
            line.SceneUid = SceneUid;
            line.CharacterUid = CharacterUid;
            line.DisplayType = DisplayTypeOption;
            line.FlowType = FlowTypeOption;
            line.DefaultText = DefaultText;
            line.Once = Once;
            line.VisibleIf = VisibleIf.Trim();
            line.EnabledIf = EnabledIf.Trim();
            line.Note = Note.Trim();
            line.Color = Color.Trim();
            line.PosX = PosX;
            line.PosY = PosY;
            line.Status = StatusOption;

            // TODO：这里存在一个问题：若数据库更新报错，但场景数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _lineDataService.UpdateLine(line); // TODO：加入保存功能后，移出
            
            _lineData.UpdateKey(line, oldId);
            SelectedRow.Update(line);
        }
        catch (Exception e)
        {
            _logService.Error($"保存失败：{e.Message}");
        }
    }

    private void OnLineTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LineTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));

            LoadFromSelection();
        }
    }

    private void LoadFromSelection()
    {
        LineTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        Id = selected.Id;
        ChapterUid = selected.ChapterUid;
        SceneUid = selected.SceneUid;
        CharacterUid = selected.CharacterUid;
        DisplayTypeOption = selected.DisplayType;
        FlowTypeOption = selected.FlowType;
        DefaultText = selected.DefaultText;
        Once = selected.Once;
        VisibleIf = selected.VisibleIf;
        EnabledIf = selected.EnabledIf;
        Note = selected.Note;
        Color = selected.Color;
        PosX = selected.PosX;
        PosY = selected.PosY;
        StatusOption = selected.Status;
    }
}
