using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Tables;

/// <summary>
/// 表示当前选中角色详情的 ViewModel，编辑角色信息时使用。
/// </summary>
public partial class CharacterDetailViewModel : ViewModelBase
{
    private readonly CharacterTableViewModel _characterTable;
    
    private readonly KeyedTableData<CharacterInfo> _characterData;
    
    private readonly CharacterDataService _characterDataService;
    private readonly ConsoleService _consoleService;
    
    public CharacterDetailViewModel(
        CharacterTableViewModel characterTable,
        ProjectSessionService projectSessionService,
        CharacterDataService characterDataService,
        ConsoleService consoleService)
    {
        _characterTable = characterTable;
        _characterTable.PropertyChanged += OnCharacterTablePropertyChanged;

        _characterData = projectSessionService.CharacterData;
        
        _characterDataService = characterDataService;
        _consoleService = consoleService;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public CharacterTableRow? SelectedRow => _characterTable.SelectedRow;
    public bool HasSelectedRow => _characterTable.HasSelectedRow;
    
    public CharacterType[] TypeOptions { get; } = Enum.GetValues<CharacterType>();
    
    public long Uid => SelectedRow?.Uid ?? 0;
    
    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Portrait { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial CharacterType CharacterType { get; set; } = CharacterType.Npc;
    
    [ObservableProperty]
    public partial string Color { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
    public string CreatedAt => SelectedRow?.CreatedAt ?? string.Empty;
    
    // ================================================================================
    // 命令
    // ================================================================================

    /// <summary>
    /// 保存当前角色的编辑内容。
    /// </summary>
    /// <remarks>
    /// 保存至项目数据库成功后，更新角色上下文和选中角色的显示内容。
    /// </remarks>
    [RelayCommand]
    private void Save()
    {
        if (!HasSelectedRow) return;

        CharacterInfo character = _characterData[SelectedRow!.Id];

        try
        {
            string oldId = character.Id;

            character.Id = Id.Trim();
            character.Name = Name.Trim();
            character.Color = Color.Trim();
            character.Type = CharacterType;
            character.Description = Description.Trim();
            character.Note = Note.Trim();

            // TODO：这里存在一个问题：若数据库更新报错，但角色数据已经更新了，会导致数据不一致。这里先不解决，等保存功能完善后再处理。
            _characterDataService.UpdateCharacter(character);  // TODO：加入保存功能后，移出
            
            _characterData.UpdateKey(character, oldId);
            SelectedRow.Update(character);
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
    /// 当角色表格的属性发生变化时触发。
    /// </summary>
    private void OnCharacterTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CharacterTableViewModel.SelectedRow))
        {
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelectedRow));
            OnPropertyChanged(nameof(Uid));
            OnPropertyChanged(nameof(CreatedAt));

            LoadFromSelection();
        }
    }

    /// <summary>
    /// 根据当前选中的角色表格行加载角色详情。
    /// </summary>
    private void LoadFromSelection()
    {
        CharacterTableRow? selected = SelectedRow;
        if (selected is null) return;

        Id = selected.Id;
        Name = selected.Name;
        Color = selected.Color;
        CharacterType = selected.Type;
        Description = selected.Description;
        Note = selected.Note;
    }
}
