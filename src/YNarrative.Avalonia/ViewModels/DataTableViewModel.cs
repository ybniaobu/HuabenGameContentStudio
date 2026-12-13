using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Services;
using YNarrative.Avalonia.ViewModels.Tables;

namespace YNarrative.Avalonia.ViewModels;

public partial class DataTableViewModel : ViewModelBase
{
    public ChapterTableViewModel ChapterTable { get; }
    public ChapterDetailViewModel ChapterDetail { get; }
    public CharacterTableViewModel CharacterTable { get; }
    public CharacterDetailViewModel CharacterDetail { get; }
    public SceneTableViewModel SceneTable { get; }
    public SceneDetailViewModel SceneDetail { get; }
    public SceneLinkTableViewModel SceneLinkTable { get; }
    public SceneLinkDetailViewModel SceneLinkDetail { get; }
    public LineTableViewModel LineTable { get; }
    public LineDetailViewModel LineDetail { get; }
    public LineLinkTableViewModel LineLinkTable { get; }
    public LineLinkDetailViewModel LineLinkDetail { get; }
    
    public DataTableViewModel()
    {
        ProjectStorage projectStorage = new();
        ProjectSessionService projectSessionService = new(projectStorage);
        LogService logService = new();

        ChapterDataService chapterDataService = new(projectStorage);
        ChapterTable = new ChapterTableViewModel(projectSessionService, chapterDataService, logService);
        ChapterDetail = new ChapterDetailViewModel(ChapterTable, projectSessionService, chapterDataService, logService);

        CharacterDataService characterDataService = new(projectStorage);
        CharacterTable = new CharacterTableViewModel(projectSessionService, characterDataService, logService);
        CharacterDetail = new CharacterDetailViewModel(CharacterTable, projectSessionService, characterDataService, logService);

        SceneDataService sceneDataService = new(projectStorage);
        SceneTable = new SceneTableViewModel(projectSessionService, sceneDataService, logService);
        SceneDetail = new SceneDetailViewModel(SceneTable, projectSessionService, sceneDataService, logService);

        SceneLinkDataService sceneLinkDataService = new(projectStorage);
        SceneLinkTable = new SceneLinkTableViewModel(projectSessionService, sceneLinkDataService, logService);
        SceneLinkDetail = new SceneLinkDetailViewModel(SceneLinkTable, projectSessionService, sceneLinkDataService, logService);

        LineDataService lineDataService = new(projectStorage);
        LineTable = new LineTableViewModel(projectSessionService, lineDataService, logService);
        LineDetail = new LineDetailViewModel(LineTable, projectSessionService, lineDataService, logService);

        LineLinkDataService lineLinkDataService = new(projectStorage);
        LineLinkTable = new LineLinkTableViewModel(projectSessionService, lineLinkDataService, logService);
        LineLinkDetail = new LineLinkDetailViewModel(LineLinkTable, projectSessionService, lineLinkDataService, logService);
    }
    
    [ActivatorUtilitiesConstructor]
    public DataTableViewModel(
        ChapterTableViewModel chapterTable,
        ChapterDetailViewModel chapterDetail,
        CharacterTableViewModel characterTable,
        CharacterDetailViewModel characterDetail,
        SceneTableViewModel sceneTable,
        SceneDetailViewModel sceneDetail,
        SceneLinkTableViewModel sceneLinkTable,
        SceneLinkDetailViewModel sceneLinkDetail,
        LineTableViewModel lineTable,
        LineDetailViewModel lineDetail,
        LineLinkTableViewModel lineLinkTable,
        LineLinkDetailViewModel lineLinkDetail)
    {
        ChapterTable = chapterTable;
        ChapterDetail = chapterDetail;
        CharacterTable = characterTable;
        CharacterDetail = characterDetail;
        SceneTable = sceneTable;
        SceneDetail = sceneDetail;
        SceneLinkTable = sceneLinkTable;
        SceneLinkDetail = sceneLinkDetail;
        LineTable = lineTable;
        LineDetail = lineDetail;
        LineLinkTable = lineLinkTable;
        LineLinkDetail = lineLinkDetail;
        
        SelectedGlobalTable = "chapters";
    }
    
    // ================================================================================
    // 选项
    // ================================================================================
    
    public string[] GlobalTables { get; } =
    [
        "chapters",
        "characters",
        "variables",
        "conditions",
        "effects"
    ];
    
    public string[] ChapterTables { get; } =
    [
        "scenes",
        "scene_links",
        "lines",
        "line_links",
        "line_locale"
    ];
    
    // ================================================================================
    // 数据表状态
    // ================================================================================
    
    [ObservableProperty]
    public partial string? SelectedGlobalTable { get; set; }

    [ObservableProperty]
    public partial string? SelectedChapterTable { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChaptersTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsCharactersTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsScenesTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsSceneLinksTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsLinesTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsLineLinksTableSelected))]
    [NotifyPropertyChangedFor(nameof(IsOtherTableSelected))]
    [NotifyPropertyChangedFor(nameof(CurrentDetail))]
    [NotifyPropertyChangedFor(nameof(HasCurrentDetail))]
    public partial string? SelectedTable { get; set; }
    
    public bool IsChaptersTableSelected => SelectedTable == "chapters";
    public bool IsCharactersTableSelected => SelectedTable == "characters";
    public bool IsScenesTableSelected => SelectedTable == "scenes";
    public bool IsSceneLinksTableSelected => SelectedTable == "scene_links";
    public bool IsLinesTableSelected => SelectedTable == "lines";
    public bool IsLineLinksTableSelected => SelectedTable == "line_links";
    public bool IsOtherTableSelected =>
        !IsChaptersTableSelected &&
        !IsCharactersTableSelected &&
        !IsScenesTableSelected &&
        !IsSceneLinksTableSelected &&
        !IsLinesTableSelected &&
        !IsLineLinksTableSelected;
    
    partial void OnSelectedGlobalTableChanged(string? value)
    {
        if (value is null) return;
        
        SelectedChapterTable = null;
        SelectedTable = value;
    }

    partial void OnSelectedChapterTableChanged(string? value)
    {
        if (value is null) return;

        SelectedGlobalTable = null;
        SelectedTable = value;
    }

    partial void OnSelectedTableChanged(string? value)
    {
        if (value == "scenes")
        {
            SceneTable.RefreshChapterOptions();
        }
        else if (value == "scene_links")
        {
            SceneLinkTable.RefreshChapterOptions();
        }
        else if (value == "lines")
        {
            LineTable.RefreshChapterOptions();
        }
        else if (value == "line_links")
        {
            LineLinkTable.RefreshChapterOptions();
        }
    }
    
    // ================================================================================
    // 侧边栏状态
    // ================================================================================
    
    public object? CurrentDetail => SelectedTable switch
    {
        "chapters" => ChapterDetail,
        "characters" => CharacterDetail,
        "scenes" => SceneDetail,
        "scene_links" => SceneLinkDetail,
        "lines" => LineDetail,
        "line_links" => LineLinkDetail,
        _ => null
    };
    
    public bool HasCurrentDetail => CurrentDetail is not null;
}