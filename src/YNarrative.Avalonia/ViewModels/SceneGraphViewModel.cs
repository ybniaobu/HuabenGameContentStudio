using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;
using YNarrative.Avalonia.ViewModels.Graph;

namespace YNarrative.Avalonia.ViewModels;

/// <summary>
/// 场景图视图模型。
/// </summary>
/// <remarks>
/// 使用场景坐标渲染节点，使用场景连线渲染边。
/// 当前支持选中场景节点或连线后进行详情编辑。
/// </remarks>
public partial class SceneGraphViewModel : ViewModelBase
{
    private readonly ProjectSessionService _projectSessionService;
    private readonly KeyedTableData<ChapterInfo> _chapterContext;
    private readonly KeyedTableData<SceneInfo> _sceneContext;
    private readonly TableData<SceneLinkInfo> _sceneLinkContext;
    private readonly SceneDataService _sceneDataService;
    private readonly SceneLinkDataService _sceneLinkDataService;
    private readonly ConsoleService _consoleService;

    public SceneGraphViewModel(
        ProjectSessionService projectSessionService,
        SceneDataService sceneDataService,
        SceneLinkDataService sceneLinkDataService,
        ConsoleService consoleService)
    {
        _projectSessionService = projectSessionService;
        _chapterContext = projectSessionService.ChapterData;
        _sceneContext = projectSessionService.SceneData;
        _sceneLinkContext = projectSessionService.SceneLinkData;
        _sceneDataService = sceneDataService;
        _sceneLinkDataService = sceneLinkDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }

    public ObservableCollection<StringOption> ChapterOptions { get; } = new();
    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = new();
    public ObservableCollection<GraphEdgeViewModel> Edges { get; } = new();

    public IReadOnlyList<EnumOption<SceneType>> SceneTypeOptions { get; } =
    [
        new(SceneType.Main, SceneType.Main.ToDisplayName()),
        new(SceneType.Side, SceneType.Side.ToDisplayName()),
        new(SceneType.Bond, SceneType.Bond.ToDisplayName()),
        new(SceneType.Event, SceneType.Event.ToDisplayName()),
        new(SceneType.Ambient, SceneType.Ambient.ToDisplayName()),
        new(SceneType.Passerby, SceneType.Passerby.ToDisplayName()),
        new(SceneType.Shop, SceneType.Shop.ToDisplayName()),
        new(SceneType.Tutorial, SceneType.Tutorial.ToDisplayName()),
        new(SceneType.Cutscene, SceneType.Cutscene.ToDisplayName())
    ];

    public IReadOnlyList<EnumOption<Status>> StatusOptions { get; } =
    [
        new(Status.Draft, Status.Draft.ToDisplayName()),
        new(Status.Review, Status.Review.ToDisplayName()),
        new(Status.Pending, Status.Pending.ToDisplayName()),
        new(Status.Done, Status.Done.ToDisplayName())
    ];

    public IReadOnlyList<EnumOption<LinkStyle>> LinkStyleOptions { get; } =
    [
        new(LinkStyle.Solid, LinkStyle.Solid.ToDisplayName()),
        new(LinkStyle.Dashed, LinkStyle.Dashed.ToDisplayName()),
        new(LinkStyle.Dotted, LinkStyle.Dotted.ToDisplayName())
    ];

    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedNode))]
    [NotifyPropertyChangedFor(nameof(SelectedNodeTitle))]
    public partial GraphNodeViewModel? SelectedNode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedEdge))]
    public partial GraphEdgeViewModel? SelectedEdge { get; set; }

    public bool HasSelectedNode => SelectedNode is not null;
    public bool HasSelectedEdge => SelectedEdge is not null;

    public string SelectedNodeTitle =>
        (SelectedNode?.Tag as SceneInfo)?.Title ?? string.Empty;

    [ObservableProperty]
    public partial double GraphWidth { get; set; } = 2600;

    [ObservableProperty]
    public partial double GraphHeight { get; set; } = 1800;

    [ObservableProperty] public partial long NodeUid { get; set; }
    [ObservableProperty] public partial long? NodeChapterUid { get; set; }
    [ObservableProperty] public partial string NodeId { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeDescription { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeNote { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeColor { get; set; } = string.Empty;
    [ObservableProperty] public partial double NodePosX { get; set; }
    [ObservableProperty] public partial double NodePosY { get; set; }
    [ObservableProperty] public partial EnumOption<SceneType>? NodeTypeOption { get; set; }
    [ObservableProperty] public partial EnumOption<Status>? NodeStatusOption { get; set; }

    [ObservableProperty] public partial long EdgeUid { get; set; }
    [ObservableProperty] public partial string EdgeFromSceneId { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeToSceneId { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeLabel { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeDescription { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeColor { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<LinkStyle>? EdgeStyleOption { get; set; }

    public void SelectEdge(GraphEdgeViewModel edge)
    {
        SelectedNode = null;
        SelectedEdge = edge;
    }

    /// <summary>
    /// 保存拖动后的节点位置。
    /// </summary>
    /// <param name="node">被拖动的场景节点。</param>
    public void CommitNodePosition(GraphNodeViewModel node)
    {
        if (node.Tag is not SceneInfo scene)
        {
            return;
        }

        try
        {
            scene.PosX = (float) Math.Max(0, node.X - 40);
            scene.PosY = (float) Math.Max(0, node.Y - 40);
            _sceneDataService.UpdateScene(scene);
            _consoleService.Info("场景位置已保存");
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存位置失败：{e.Message}");
        }
    }

    [RelayCommand]
    private void SaveNode()
    {
        if (SelectedNode?.Tag is not SceneInfo scene)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(NodeId) || string.IsNullOrWhiteSpace(NodeTitle))
        {
            _consoleService.Error("保存失败：场景 ID 和标题不能为空");
            return;
        }

        try
        {
            string oldId = scene.Id;

            scene.Id = NodeId.Trim();
            scene.Title = NodeTitle.Trim();
            scene.Description = NodeDescription.Trim();
            scene.Note = NodeNote.Trim();
            scene.Color = NodeColor.Trim();
            scene.PosX = (float) NodePosX;
            scene.PosY = (float) NodePosY;
            scene.Type = NodeTypeOption?.Value ?? SceneType.Main;
            scene.Status = NodeStatusOption?.Value ?? Status.Draft;

            _sceneDataService.UpdateScene(scene);
            if (!string.Equals(oldId, scene.Id, StringComparison.Ordinal))
            {
                _sceneContext.UpdateKey(scene, oldId);
            }

            string selectedKey = scene.Id;
            BuildGraph();
            SelectedNode = Nodes.FirstOrDefault(node => node.Key == selectedKey);

            _consoleService.Info("场景已保存");
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }

    [RelayCommand]
    private void SaveEdge()
    {
        if (SelectedEdge?.Tag is not SceneLinkInfo link)
        {
            return;
        }

        try
        {
            long selectedUid = link.Uid;

            link.Label = EdgeLabel.Trim();
            link.Note = EdgeDescription.Trim();
            link.Color = EdgeColor.Trim();
            link.Style = EdgeStyleOption?.Value ?? LinkStyle.Solid;

            _sceneLinkDataService.UpdateSceneLink(link);
            BuildGraph();

            GraphEdgeViewModel? edge = Edges.FirstOrDefault(item =>
                item.Tag is SceneLinkInfo itemLink && itemLink.Uid == selectedUid);
            if (edge is not null)
            {
                SelectEdge(edge);
            }

            _consoleService.Info("场景连线已保存");
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }

    private void OnProjectOpened()
    {
        RefreshChapterOptions();
    }

    private void OnProjectClosed()
    {
        SelectedNode = null;
        SelectedEdge = null;
        Nodes.Clear();
        Edges.Clear();
        ChapterOptions.Clear();
        SelectedChapterOption = null;
    }

    private void RefreshChapterOptions()
    {
        string? selectedChapterId = SelectedChapterOption?.Id;

        ChapterOptions.Clear();
        ChapterOptions.Add(new StringOption(OptionIds.Unassigned, "未归档"));

        for (int i = 0; i < _chapterContext.Count; i++)
        {
            ChapterInfo chapter = _chapterContext[i];
            ChapterOptions.Add(new StringOption(chapter.Id, $"{chapter.Id} {chapter.Title}"));
        }

        SelectedChapterOption = ChapterOptions.FirstOrDefault(
            option => option.Id == selectedChapterId)
            ?? ChapterOptions.FirstOrDefault();

        BuildGraph();
    }

    private void BuildGraph()
    {
        string? chapterId = SelectedChapterOption?.Id;
        bool unassigned = chapterId == OptionIds.Unassigned;
        ChapterInfo? chapter = string.IsNullOrWhiteSpace(chapterId) || unassigned
            ? null
            : _chapterContext[chapterId];

        SceneInfo[] scenes = unassigned
            ? _sceneContext.Items
                .Where(scene => scene.ChapterUid is null)
                .OrderBy(scene => scene.Id)
                .ToArray()
            : chapter is null
                ? []
                : _sceneContext.Items
                    .Where(scene => scene.ChapterUid == chapter.Uid)
                    .OrderBy(scene => scene.Id)
                    .ToArray();

        SelectedNode = null;
        SelectedEdge = null;
        Nodes.Clear();
        Edges.Clear();

        Dictionary<long, GraphNodeViewModel> nodesByUid = new();
        float maxX = 0;
        float maxY = 0;

        for (int i = 0; i < scenes.Length; i++)
        {
            SceneInfo scene = scenes[i];
            float x = scene.PosX != 0 || scene.PosY != 0
                ? scene.PosX + 40
                : 80 + (i % 4) * 220;
            float y = scene.PosX != 0 || scene.PosY != 0
                ? scene.PosY + 40
                : 80 + (i / 4) * 140;

            GraphNodeViewModel node = new()
            {
                Key = scene.Id,
                Title = scene.Title,
                Subtitle = scene.Id,
                X = x,
                Y = y,
                Color = string.IsNullOrWhiteSpace(scene.Color) ? "#FFFFFF" : scene.Color,
                Tag = scene
            };

            Nodes.Add(node);
            nodesByUid[scene.Uid] = node;
            maxX = Math.Max(maxX, x + node.Width);
            maxY = Math.Max(maxY, y + node.Height);
        }

        if (chapter is not null || unassigned)
        {
            for (int i = 0; i < _sceneLinkContext.Count; i++)
            {
                SceneLinkInfo link = _sceneLinkContext[i];

                if (unassigned
                        ? link.ChapterUid is not null
                        : link.ChapterUid != chapter!.Uid)
                {
                    continue;
                }

                if (nodesByUid.TryGetValue(link.FromSceneUid ?? 0, out GraphNodeViewModel? from) &&
                    nodesByUid.TryGetValue(link.ToSceneUid ?? 0, out GraphNodeViewModel? to))
                {
                    Edges.Add(new GraphEdgeViewModel(
                        from,
                        to,
                        link.Label,
                        link,
                        link.Style.ToGraphStyle()));
                }
            }
        }

        GraphWidth = Math.Max(2600, maxX + 120);
        GraphHeight = Math.Max(1800, maxY + 120);

        if (Nodes.Count > 0)
        {
            SelectedNode = Nodes[0];
        }
    }

    private void LoadNodeDetails(SceneInfo? scene)
    {
        if (scene is null)
        {
            NodeUid = 0;
            NodeChapterUid = 0;
            NodeId = string.Empty;
            NodeTitle = string.Empty;
            NodeDescription = string.Empty;
            NodeNote = string.Empty;
            NodeColor = string.Empty;
            NodePosX = 0;
            NodePosY = 0;
            NodeTypeOption = null;
            NodeStatusOption = null;
            return;
        }

        NodeUid = scene.Uid;
        NodeChapterUid = scene.ChapterUid;
        NodeId = scene.Id;
        NodeTitle = scene.Title;
        NodeDescription = scene.Description;
        NodeNote = scene.Note;
        NodeColor = scene.Color;
        NodePosX = scene.PosX;
        NodePosY = scene.PosY;
        NodeTypeOption = SceneTypeOptions.FirstOrDefault(option => option.Value == scene.Type);
        NodeStatusOption = StatusOptions.FirstOrDefault(option => option.Value == scene.Status);
    }

    private void LoadEdgeDetails(SceneLinkInfo? link)
    {
        if (link is null)
        {
            EdgeUid = 0;
            EdgeFromSceneId = string.Empty;
            EdgeToSceneId = string.Empty;
            EdgeLabel = string.Empty;
            EdgeDescription = string.Empty;
            EdgeColor = string.Empty;
            EdgeStyleOption = null;
            return;
        }

        EdgeUid = link.Uid;
        EdgeFromSceneId = _sceneContext.Items
            .FirstOrDefault(scene => scene.Uid == link.FromSceneUid)?.Id
            ?? link.FromSceneUid.ToString();
        EdgeToSceneId = _sceneContext.Items
            .FirstOrDefault(scene => scene.Uid == link.ToSceneUid)?.Id
            ?? link.ToSceneUid.ToString();
        EdgeLabel = link.Label;
        EdgeDescription = link.Note;
        EdgeColor = link.Color;
        EdgeStyleOption = LinkStyleOptions.FirstOrDefault(option => option.Value == link.Style);
    }

    partial void OnSelectedNodeChanged(GraphNodeViewModel? value)
    {
        if (value is null)
        {
            LoadNodeDetails(null);
            return;
        }

        SelectedEdge = null;
        LoadNodeDetails(value.Tag as SceneInfo);
    }

    partial void OnSelectedEdgeChanged(GraphEdgeViewModel? value)
    {
        foreach (GraphEdgeViewModel edge in Edges)
        {
            edge.IsSelected = ReferenceEquals(edge, value);
        }

        if (value is null)
        {
            LoadEdgeDetails(null);
            return;
        }

        SelectedNode = null;
        LoadEdgeDetails(value.Tag as SceneLinkInfo);
    }

    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        BuildGraph();
    }
}
