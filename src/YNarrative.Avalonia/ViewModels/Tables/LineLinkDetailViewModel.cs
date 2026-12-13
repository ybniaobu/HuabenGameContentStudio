using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 编辑当前选中台词连线的详情。
/// </summary>
public partial class LineLinkDetailViewModel : ViewModelBase
{
    private readonly LineLinkTableViewModel _lineLinkTable;
    private readonly KeyedTableData<LineInfo> _lineContext;
    private readonly UidTableData<LineLinkInfo> _lineLinkContext;
    private readonly LineLinkDataService _lineLinkDataService;
    private readonly LogService _logService;

    public LineLinkDetailViewModel(
        LineLinkTableViewModel lineLinkTable,
        ProjectSessionService projectSessionService,
        LineLinkDataService lineLinkDataService,
        LogService logService)
    {
        _lineLinkTable = lineLinkTable;
        _lineLinkTable.PropertyChanged += OnLineLinkTablePropertyChanged;
        _lineContext = projectSessionService.LineData;
        _lineLinkContext = projectSessionService.LineLinkData;
        _lineLinkDataService = lineLinkDataService;
        _logService = logService;
    }

    public LineLinkTableRow? SelectedRow => _lineLinkTable.SelectedRow;
    public bool HasSelectedRow => _lineLinkTable.HasSelectedRow;
    public long Uid => SelectedRow?.Uid ?? 0;
    public long ChapterUid => SelectedRow?.ChapterUid ?? 0;
    public long SceneUid => SelectedRow?.SceneUid ?? 0;

    public ObservableCollection<StringOption> FromLineOptions { get; } = new();
    public ObservableCollection<StringOption> ToLineOptions { get; } = new();

    [ObservableProperty]
    public partial StringOption? SelectedFromLine { get; set; }

    [ObservableProperty]
    public partial StringOption? SelectedToLine { get; set; }

    [ObservableProperty]
    public partial int Seq { get; set; } = 1;

    [ObservableProperty]
    public partial string Label { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    [RelayCommand]
    private void Save()
    {
        LineLinkTableRow? selected = SelectedRow;

        if (selected is null)
        {
            return;
        }

        if (SelectedFromLine?.Id is not string fromId ||
            SelectedToLine?.Id is not string toId)
        {
            _logService.Error("保存失败：必须选择起点和终点台词");
            return;
        }

        LineInfo? fromLine = _lineContext[fromId];
        LineInfo? toLine = _lineContext[toId];

        if (fromLine is null || toLine is null)
        {
            _logService.Error("保存失败：台词不存在");
            return;
        }

        if (fromLine.Uid == toLine.Uid)
        {
            _logService.Error("保存失败：起点和终点不能相同");
            return;
        }

        if (Seq < 1)
        {
            _logService.Error("保存失败：Seq 必须大于等于 1");
            return;
        }

        LineLinkInfo? lineLink = _lineLinkContext.Items
            .FirstOrDefault(item => item.Uid == selected.Uid);

        if (lineLink is null)
        {
            _logService.Error("保存失败：未找到台词连线");
            return;
        }

        try
        {
            lineLink.FromLine = fromLine.Uid;
            lineLink.ToLine = toLine.Uid;
            lineLink.Seq = Seq;
            lineLink.Label = Label.Trim();
            lineLink.Note = Note.Trim();

            _lineLinkDataService.UpdateLineLink(lineLink);
            selected.Update(lineLink);

            _logService.Info("已保存");
        }
        catch (Exception e)
        {
            _logService.Error($"保存失败：{e.Message}");
        }
    }

    private void OnLineLinkTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LineLinkTableViewModel.SelectedRow))
        {
            return;
        }

        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(HasSelectedRow));
        OnPropertyChanged(nameof(Uid));
        OnPropertyChanged(nameof(ChapterUid));
        OnPropertyChanged(nameof(SceneUid));

        LoadFromSelection();
    }

    private void LoadFromSelection()
    {
        LineLinkTableRow? selected = SelectedRow;

        FromLineOptions.Clear();
        ToLineOptions.Clear();

        if (selected is null) return;

        LineInfo[] lines = _lineContext.Items
            .Where(line => line.SceneUid == selected.SceneUid)
            .OrderBy(line => line.Id)
            .ToArray();

        foreach (LineInfo line in lines)
        {
            FromLineOptions.Add(new StringOption(line.Id, $"{line.Id} {line.DefaultText}"));
            ToLineOptions.Add(new StringOption(line.Id, $"{line.Id} {line.DefaultText}"));
        }

        SelectedFromLine = FromLineOptions.FirstOrDefault(option => option.Id == _lineContext[selected.Uid].Id);
        SelectedToLine = ToLineOptions.FirstOrDefault(option => option.Id == _lineContext[selected.Uid].Id);
        Seq = selected.Seq;
        Label = selected.Label;
        Note = selected.Note;
    }
}
