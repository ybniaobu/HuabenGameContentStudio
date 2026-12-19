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
/// 节点图视图模型。
/// </summary>
/// <remarks>
/// 使用台词坐标渲染节点，使用台词连线渲染边。
/// 当前支持选中台词节点或连线后进行详情编辑。
/// </remarks>
public partial class NodeGraphViewModel : ViewModelBase
{
    private readonly ProjectSessionService _projectSessionService;
    private readonly KeyedTableData<ChapterInfo> _chapterContext;
    private readonly KeyedTableData<SceneInfo> _sceneContext;
    private readonly KeyedTableData<CharacterInfo> _characterContext;
    private readonly KeyedTableData<LineInfo> _lineContext;
    private readonly TableData<LineLinkInfo> _lineLinkContext;
    private readonly LineDataService _lineDataService;
    private readonly LineLinkDataService _lineLinkDataService;
    private readonly ConsoleService _consoleService;

    public NodeGraphViewModel(
        ProjectSessionService projectSessionService,
        LineDataService lineDataService,
        LineLinkDataService lineLinkDataService,
        ConsoleService consoleService)
    {
        _projectSessionService = projectSessionService;
        _chapterContext = projectSessionService.ChapterData;
        _sceneContext = projectSessionService.SceneData;
        _characterContext = projectSessionService.CharacterData;
        _lineContext = projectSessionService.LineData;
        _lineLinkContext = projectSessionService.LineLinkData;
        _lineDataService = lineDataService;
        _lineLinkDataService = lineLinkDataService;
        _consoleService = consoleService;

        _projectSessionService.ProjectOpened += OnProjectOpened;
        _projectSessionService.ProjectClosed += OnProjectClosed;
    }

    public ObservableCollection<StringOption> ChapterOptions { get; } = new();
    public ObservableCollection<StringOption> SceneOptions { get; } = new();
    public ObservableCollection<StringOption> CharacterOptions { get; } = new();
    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = new();
    public ObservableCollection<GraphEdgeViewModel> Edges { get; } = new();

    public IReadOnlyList<EnumOption<LineDisplayType>> DisplayTypeOptions { get; } =
    [
        new(LineDisplayType.Common, LineDisplayType.Common.ToDisplayName()),
        new(LineDisplayType.Option, LineDisplayType.Option.ToDisplayName()),
        new(LineDisplayType.Stage, LineDisplayType.Stage.ToDisplayName()),
        new(LineDisplayType.Event, LineDisplayType.Event.ToDisplayName()),
        new(LineDisplayType.Comment, LineDisplayType.Comment.ToDisplayName())
    ];

    public IReadOnlyList<EnumOption<LineFlowType>> FlowTypeOptions { get; } =
    [
        new(LineFlowType.Next, LineFlowType.Next.ToDisplayName()),
        new(LineFlowType.Choice, LineFlowType.Choice.ToDisplayName()),
        new(LineFlowType.Random, LineFlowType.Random.ToDisplayName()),
        new(LineFlowType.End, LineFlowType.End.ToDisplayName()),
        new(LineFlowType.Comment, LineFlowType.Comment.ToDisplayName())
    ];

    public IReadOnlyList<EnumOption<LinkStyle>> LineLinkStyleOptions { get; } =
    [
        new(LinkStyle.Solid, LinkStyle.Solid.ToDisplayName()),
        new(LinkStyle.Dashed, LinkStyle.Dashed.ToDisplayName()),
        new(LinkStyle.Dotted, LinkStyle.Dotted.ToDisplayName())
    ];

    public IReadOnlyList<EnumOption<Status>> StatusOptions { get; } =
    [
        new(Status.Draft, Status.Draft.ToDisplayName()),
        new(Status.Review, Status.Review.ToDisplayName()),
        new(Status.Pending, Status.Pending.ToDisplayName()),
        new(Status.Done, Status.Done.ToDisplayName())
    ];

    [ObservableProperty]
    public partial StringOption? SelectedChapterOption { get; set; }

    [ObservableProperty]
    public partial StringOption? SelectedSceneOption { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedNode))]
    public partial GraphNodeViewModel? SelectedNode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedEdge))]
    public partial GraphEdgeViewModel? SelectedEdge { get; set; }

    public bool HasSelectedNode => SelectedNode is not null;
    public bool HasSelectedEdge => SelectedEdge is not null;

    [ObservableProperty]
    public partial double GraphWidth { get; set; } = 2600;

    [ObservableProperty]
    public partial double GraphHeight { get; set; } = 1800;

    [ObservableProperty] public partial long NodeUid { get; set; }
    [ObservableProperty] public partial long? NodeChapterUid { get; set; }
    [ObservableProperty] public partial long? NodeSceneUid { get; set; }
    [ObservableProperty] public partial string NodeSceneId { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeId { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<LineDisplayType>? NodeDisplayTypeOption { get; set; }
    [ObservableProperty] public partial EnumOption<LineFlowType>? NodeFlowTypeOption { get; set; }
    [ObservableProperty] public partial StringOption? NodeCharacterOption { get; set; }
    [ObservableProperty] public partial string NodeDefaultText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool NodeOnce { get; set; }
    [ObservableProperty] public partial string NodeVisibleIf { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeEnabledIf { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeNote { get; set; } = string.Empty;
    [ObservableProperty] public partial string NodeColor { get; set; } = string.Empty;
    [ObservableProperty] public partial float NodePosX { get; set; }
    [ObservableProperty] public partial float NodePosY { get; set; }
    [ObservableProperty] public partial EnumOption<Status>? NodeStatusOption { get; set; }

    [ObservableProperty] public partial long EdgeUid { get; set; }
    [ObservableProperty] public partial string EdgeFromLineId { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeToLineId { get; set; } = string.Empty;
    [ObservableProperty] public partial int EdgeSeq { get; set; } = 1;
    [ObservableProperty] public partial string EdgeLabel { get; set; } = string.Empty;
    [ObservableProperty] public partial string EdgeNote { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<LinkStyle>? EdgeStyleOption { get; set; }

    public void SelectEdge(GraphEdgeViewModel edge)
    {
        SelectedNode = null;
        SelectedEdge = edge;
    }

    /// <summary>
    /// 保存拖动后的节点位置。
    /// </summary>
    /// <param name="node">被拖动的台词节点。</param>
    public void CommitNodePosition(GraphNodeViewModel node)
    {
        if (node.Tag is not LineInfo line)
        {
            return;
        }

        try
        {
            line.PosX = Math.Max(0f, node.X - 40f);
            line.PosY = Math.Max(0f, node.Y - 40f);
            _lineDataService.UpdateLine(line);
            _consoleService.Info("台词位置已保存");
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存位置失败：{e.Message}");
        }
    }

    [RelayCommand]
    private void SaveNode()
    {
        if (SelectedNode?.Tag is not LineInfo line)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(NodeId))
        {
            _consoleService.Error("保存失败：台词 ID 不能为空");
            return;
        }

        long? characterUid = null;
        if (!string.IsNullOrWhiteSpace(NodeCharacterOption?.Id))
        {
            CharacterInfo? character = _characterContext[NodeCharacterOption.Id];
            if (character is null)
            {
                _consoleService.Error("保存失败：角色不存在");
                return;
            }

            characterUid = character.Uid;
        }

        try
        {
            string oldId = line.Id;

            line.Id = NodeId.Trim();
            line.DisplayType = NodeDisplayTypeOption?.Value ?? LineDisplayType.Common;
            line.FlowType = NodeFlowTypeOption?.Value ?? LineFlowType.Next;
            line.CharacterUid = characterUid;
            line.DefaultText = NodeDefaultText;
            line.Once = NodeOnce;
            line.VisibleIf = NodeVisibleIf.Trim();
            line.EnabledIf = NodeEnabledIf.Trim();
            line.Note = NodeNote.Trim();
            line.Color = NodeColor.Trim();
            line.PosX = NodePosX;
            line.PosY = NodePosY;
            line.Status = NodeStatusOption?.Value ?? Status.Draft;

            _lineDataService.UpdateLine(line);
            if (!string.Equals(oldId, line.Id, StringComparison.Ordinal))
            {
                _lineContext.UpdateKey(line, oldId);
            }

            string selectedKey = line.Id;
            BuildGraph();
            SelectedNode = Nodes.FirstOrDefault(node => node.Key == selectedKey);

            _consoleService.Info("台词已保存");
        }
        catch (Exception e)
        {
            _consoleService.Error($"保存失败：{e.Message}");
        }
    }

    [RelayCommand]
    private void SaveEdge()
    {
        if (SelectedEdge?.Tag is not LineLinkInfo link)
        {
            return;
        }

        if (EdgeSeq < 1)
        {
            _consoleService.Error("保存失败：Seq 必须大于等于 1");
            return;
        }

        try
        {
            long selectedUid = link.Uid;

            link.Seq = EdgeSeq;
            link.Label = EdgeLabel.Trim();
            link.Note = EdgeNote.Trim();
            link.Style = EdgeStyleOption?.Value ?? LinkStyle.Solid;

            _lineLinkDataService.UpdateLineLink(link);
            BuildGraph();

            GraphEdgeViewModel? edge = Edges.FirstOrDefault(item =>
                item.Tag is LineLinkInfo itemLink && itemLink.Uid == selectedUid);
            if (edge is not null)
            {
                SelectEdge(edge);
            }

            _consoleService.Info("台词连线已保存");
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
        SceneOptions.Clear();
        CharacterOptions.Clear();
        SelectedChapterOption = null;
        SelectedSceneOption = null;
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

        RefreshSceneOptions();
    }

    private void RefreshSceneOptions()
    {
        string? selectedSceneId = SelectedSceneOption?.Id;
        string? chapterId = SelectedChapterOption?.Id;
        bool unassignedChapter = chapterId == OptionIds.Unassigned;
        ChapterInfo? chapter = string.IsNullOrWhiteSpace(chapterId) || unassignedChapter
            ? null
            : _chapterContext[chapterId];

        SceneOptions.Clear();
        SceneOptions.Add(new StringOption(OptionIds.Unassigned, "未归档场景"));

        for (int i = 0; i < _sceneContext.Count; i++)
        {
            SceneInfo scene = _sceneContext[i];

            if (unassignedChapter && scene.ChapterUid is not null)
            {
                continue;
            }

            if (chapter is not null && scene.ChapterUid != chapter.Uid)
            {
                continue;
            }

            SceneOptions.Add(new StringOption(scene.Id, $"{scene.Id} {scene.Title}"));
        }

        SelectedSceneOption = SceneOptions.FirstOrDefault(
            option => option.Id == selectedSceneId)
            ?? SceneOptions.FirstOrDefault();

        BuildGraph();
    }

    private void RefreshCharacterOptions()
    {
        string? selectedCharacterId = NodeCharacterOption?.Id;

        CharacterOptions.Clear();
        CharacterOptions.Add(new StringOption(null, "无"));

        for (int i = 0; i < _characterContext.Count; i++)
        {
            CharacterInfo character = _characterContext[i];
            CharacterOptions.Add(new StringOption(character.Id, character.Name));
        }

        NodeCharacterOption = CharacterOptions.FirstOrDefault(
            option => option.Id == selectedCharacterId)
            ?? CharacterOptions[0];
    }

    private void BuildGraph()
    {
        string? sceneId = SelectedSceneOption?.Id;
        bool unassignedScene = sceneId == OptionIds.Unassigned;
        SceneInfo? scene = string.IsNullOrWhiteSpace(sceneId) || unassignedScene
            ? null
            : _sceneContext[sceneId];

        LineInfo[] lines = unassignedScene
            ? _lineContext.Items
                .Where(line => line.SceneUid is null)
                .OrderBy(line => line.Id)
                .ToArray()
            : scene is null
                ? []
                : _lineContext.Items
                    .Where(line => line.SceneUid == scene.Uid)
                    .OrderBy(line => line.Id)
                    .ToArray();

        SelectedNode = null;
        SelectedEdge = null;
        Nodes.Clear();
        Edges.Clear();

        Dictionary<long, GraphNodeViewModel> nodesByUid = new();
        float maxX = 0;
        float maxY = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            LineInfo line = lines[i];
            float x = line.PosX != 0 || line.PosY != 0
                ? line.PosX + 40
                : 80 + (i % 4) * 220;
            float y = line.PosX != 0 || line.PosY != 0
                ? line.PosY + 40
                : 80 + (i / 4) * 140;

            GraphNodeViewModel node = new()
            {
                Key = line.Id,
                Title = line.Id,
                Subtitle = line.DefaultText,
                X = x,
                Y = y,
                Color = string.IsNullOrWhiteSpace(line.Color) ? "#FFFFFF" : line.Color,
                Tag = line
            };

            Nodes.Add(node);
            nodesByUid[line.Uid] = node;
            maxX = Math.Max(maxX, x + node.Width);
            maxY = Math.Max(maxY, y + node.Height);
        }

        if (scene is not null || unassignedScene)
        {
            for (int i = 0; i < _lineLinkContext.Count; i++)
            {
                LineLinkInfo link = _lineLinkContext[i];

                if (unassignedScene
                        ? link.SceneUid is not null
                        : link.SceneUid != scene!.Uid)
                {
                    continue;
                }

                if (nodesByUid.TryGetValue(link.FromLineUid ?? 0, out GraphNodeViewModel? from) &&
                    nodesByUid.TryGetValue(link.ToLineUid ?? 0, out GraphNodeViewModel? to))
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

    private void LoadNodeDetails(LineInfo? line)
    {
        if (line is null)
        {
            NodeUid = 0;
            NodeChapterUid = 0;
            NodeSceneUid = 0;
            NodeSceneId = string.Empty;
            NodeId = string.Empty;
            NodeDisplayTypeOption = null;
            NodeFlowTypeOption = null;
            NodeCharacterOption = CharacterOptions.Count > 0 ? CharacterOptions[0] : null;
            NodeDefaultText = string.Empty;
            NodeOnce = false;
            NodeVisibleIf = string.Empty;
            NodeEnabledIf = string.Empty;
            NodeNote = string.Empty;
            NodeColor = string.Empty;
            NodePosX = 0;
            NodePosY = 0;
            NodeStatusOption = null;
            return;
        }

        RefreshCharacterOptions();

        NodeUid = line.Uid;
        NodeChapterUid = line.ChapterUid;
        NodeSceneUid = line.SceneUid;
        NodeSceneId = _sceneContext.Items
            .FirstOrDefault(scene => scene.Uid == line.SceneUid)?.Id
            ?? string.Empty;
        NodeId = line.Id;
        NodeDisplayTypeOption = DisplayTypeOptions.FirstOrDefault(option => option.Value == line.DisplayType);
        NodeFlowTypeOption = FlowTypeOptions.FirstOrDefault(option => option.Value == line.FlowType);
        NodeCharacterOption = CharacterOptions.FirstOrDefault(option =>
            option.Id == _characterContext.Items
                .FirstOrDefault(character => character.Uid == line.CharacterUid)?.Id)
            ?? CharacterOptions[0];
        NodeDefaultText = line.DefaultText;
        NodeOnce = line.Once;
        NodeVisibleIf = line.VisibleIf;
        NodeEnabledIf = line.EnabledIf;
        NodeNote = line.Note;
        NodeColor = line.Color;
        NodePosX = line.PosX;
        NodePosY = line.PosY;
        NodeStatusOption = StatusOptions.FirstOrDefault(option => option.Value == line.Status);
    }

    private void LoadEdgeDetails(LineLinkInfo? link)
    {
        if (link is null)
        {
            EdgeUid = 0;
            EdgeFromLineId = string.Empty;
            EdgeToLineId = string.Empty;
            EdgeSeq = 1;
            EdgeLabel = string.Empty;
            EdgeNote = string.Empty;
            EdgeStyleOption = null;
            return;
        }

        EdgeUid = link.Uid;
        EdgeFromLineId = _lineContext.Items
            .FirstOrDefault(line => line.Uid == link.FromLineUid)?.Id
            ?? link.FromLineUid.ToString();
        EdgeToLineId = _lineContext.Items
            .FirstOrDefault(line => line.Uid == link.ToLineUid)?.Id
            ?? link.ToLineUid.ToString();
        EdgeSeq = link.Seq;
        EdgeLabel = link.Label;
        EdgeNote = link.Note;
        EdgeStyleOption = LineLinkStyleOptions.FirstOrDefault(option => option.Value == link.Style);
    }

    partial void OnSelectedNodeChanged(GraphNodeViewModel? value)
    {
        if (value is null)
        {
            LoadNodeDetails(null);
            return;
        }

        SelectedEdge = null;
        LoadNodeDetails(value.Tag as LineInfo);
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
        LoadEdgeDetails(value.Tag as LineLinkInfo);
    }

    partial void OnSelectedChapterOptionChanged(StringOption? value)
    {
        RefreshSceneOptions();
    }

    partial void OnSelectedSceneOptionChanged(StringOption? value)
    {
        BuildGraph();
    }
}
