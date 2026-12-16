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
/// 表示 <c>characters</c> 表格中的一行显示数据，供 TableView 绑定。
/// </summary>
/// <remarks>
/// 该类只负责显示，数据仍以 <see cref="CharacterInfo"/> 为准
/// TODO: 未来大型表格可能需要使用虚拟化技术来优化性能。
/// </remarks>
public partial class CharacterTableRow : ObservableObject
{
    [ObservableProperty]
    public partial long Uid { get; set; }
    
    [ObservableProperty]
    public partial string Id { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Portrait { get; set; } = string.Empty;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypeText))]
    public partial CharacterType Type { get; set; } = CharacterType.Npc;
    
    public string TypeText => Type.ToDisplayName();
    
    [ObservableProperty]
    public partial string Color { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial string CreatedAt { get; set; } = string.Empty;

    /// <summary>
    /// 使用角色数据初始化表格行。
    /// </summary>
    /// <param name="character">角色数据。</param>
    public CharacterTableRow(CharacterInfo character)
    {
        Uid = character.Uid;
        CreatedAt = character.CreatedAt.ToDisplayText();
        Update(character);
    }

    /// <summary>
    /// 使用最新的角色数据更新当前行。
    /// </summary>
    /// <param name="character">最新的角色数据。</param>
    public void Update(CharacterInfo character)
    {
        Id = character.Id;
        Name = character.Name;
        Color = character.Color;
        Type = character.Type;
        Description = character.Description;
        Note = character.Note;
    }
}

/// <summary>
/// 表示 <c>characters</c> 表格的 ViewModel，负责管理表格行的显示和操作。
/// </summary>
public partial class CharacterTableViewModel : ViewModelBase
{
    private readonly KeyedTableData<CharacterInfo> _characterData;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly CharacterDataService _characterDataService;
    private readonly ConsoleService _consoleService;
    
    public CharacterTableViewModel(
        ProjectSessionService projectSessionService, 
        CharacterDataService characterDataService, 
        ConsoleService consoleService)
    {
        _characterData = projectSessionService.CharacterData;
        
        _projectSessionService = projectSessionService;
        _characterDataService = characterDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }
    
    // ================================================================================
    // 观察字段
    // ================================================================================
    
    public ObservableCollection<CharacterTableRow> Rows { get; } = new();
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRow))]
    public partial CharacterTableRow? SelectedRow { get; set; }
    
    [ObservableProperty]
    public partial int SelectedRowIndex { get; set; } = -1;
    
    public bool HasSelectedRow => SelectedRow is not null;
    
    // ================================================================================
    // 命令
    // ================================================================================

    /// <summary>
    /// 添加新角色。
    /// </summary>
    /// <remarks>
    /// 自动生成 <c>Uid</c> 和 <c>char*</c> 格式的业务 ID，
    /// 写入数据库后同步写入 <see cref="ProjectSessionService.CharacterData"/> 和 <see cref="Rows"/>，并选中新行。
    /// </remarks>
    [RelayCommand]
    private void AddCharacter()
    {
        CharacterInfo character = new()
        {
            Uid = UidGenerator.CreateUid(),
            Id = NextCharacterId(),
            Name = "新角色",
            Color = string.Empty,
            Type = CharacterType.Npc,
            Description = string.Empty,
            Note = string.Empty
        };

        try
        {
            _characterDataService.AddCharacter(character); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"添加角色失败: {e.Message}");
            return;
        }

        _characterData.Add(character);
        CharacterTableRow row = new(character);
        Rows.Add(row);
        SelectedRowIndex = Rows.Count - 1;
    }

    /// <summary>
    /// 删除当前选中的角色。
    /// </summary>
    /// <remarks>
    /// 删除顺序为数据库、上下文、表格行。
    /// 删除后优先选中原位置的行；如果删除的是最后一行，则选中前一行。
    /// </remarks>
    [RelayCommand]
    private void DeleteCharacter()
    {
        CharacterTableRow? selected = SelectedRow;
        if (selected is null) return;
        
        CharacterInfo character = _characterData[selected.Id];

        try
        {
            _characterDataService.DeleteCharacter(character); // TODO：加入保存功能后，移出
        }
        catch (SqliteException e)
        {
            _consoleService.Error($"删除角色失败: {e.Message}");
            return;
        }

        _characterData.Remove(character);
        int index = SelectedRowIndex;
        Rows.RemoveAt(SelectedRowIndex); // 删除后会自动将 SelectedRowIndex 设置为 -1
        
        // 如果删除的是最后一行，则选中前一行，否则选中当前行
        SelectedRowIndex = Rows.Count == 0 ? -1 : Math.Min(index, Rows.Count - 1);
    }
    
    // ================================================================================
    // 私有方法
    // ================================================================================

    /// <summary>
    /// 项目打开后加载角色数据并重建显示表格行。
    /// </summary>
    private void OnProjectOpened()
    {
        for (int i = 0; i < _characterData.Count; i++)
        {
            CharacterInfo character = _characterData[i];
            Rows.Add(new CharacterTableRow(character));
        }
    }

    /// <summary>
    /// 项目关闭后重置选中行，并清空显示角色表格。
    /// </summary>
    private void OnProjectClosed()
    {
        SelectedRowIndex = -1;
        Rows.Clear();
    }

    /// <summary>
    /// 生成下一个角色业务 ID。
    /// </summary>
    /// <returns>形如 <c>char0001</c> 的下一个角色业务 ID。</returns>
    private string NextCharacterId()
    {
        int maxNumber = 0;

        for (int i = 0; i < _characterData.Count; i++)
        {
            CharacterInfo row = _characterData[i];
            if (!row.Id.StartsWith("char", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (int.TryParse(row.Id.AsSpan(4), out int number))
            {
                maxNumber = Math.Max(maxNumber, number);
            }
        }

        return $"char{maxNumber + 1:0000}"; // 四位
    }
}
