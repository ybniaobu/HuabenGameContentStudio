using System;
using System.Collections.Generic;
using System.Linq;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责对项目数据进行烘焙前的验证。
/// </summary>
public sealed class BakeValidationService
{
    private readonly ProjectSessionService _projectSessionService;

    public BakeValidationService(ProjectSessionService projectSessionService)
    {
        _projectSessionService = projectSessionService;
    }

    public IReadOnlyList<BakeIssue> Validate(IReadOnlySet<BakeValidationRule> rules)
    {
        List<BakeIssue> issues = new();

        if (!_projectSessionService.IsProjectOpened)
        {
            issues.Add(Error("project", "没有打开项目。"));
            return issues;
        }

        KeyedTableData<ChapterInfo> chapters = _projectSessionService.ChapterData;
        KeyedTableData<CharacterInfo> characters = _projectSessionService.CharacterData;
        KeyedTableData<SceneInfo> scenes = _projectSessionService.SceneData;
        KeyedTableData<LineInfo> lines = _projectSessionService.LineData;
        UidTableData<LineLinkInfo> lineLinks = _projectSessionService.LineLinkData;

        Dictionary<long, ChapterInfo> chapterByUid = chapters.Items
            .GroupBy(chapter => chapter.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        Dictionary<long, SceneInfo> sceneByUid = scenes.Items
            .GroupBy(scene => scene.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        Dictionary<long, LineInfo> lineByUid = lines.Items
            .GroupBy(line => line.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        if (rules.Contains(BakeValidationRule.ChapterTitleRequired))
        {
            ValidateChapterTitles(chapters, issues);
        }

        if (rules.Contains(BakeValidationRule.CharacterNameRequired))
        {
            ValidateCharacterNames(characters, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneChapterRequired))
        {
            ValidateSceneChapters(scenes, chapterByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneEntryLineRequired))
        {
            ValidateSceneEntryLines(scenes, lineByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneEntryLineReferenceMatch))
        {
            ValidateSceneEntryLineReferences(scenes, lineByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineChapterRequired))
        {
            ValidateLineChapters(lines, chapterByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineSceneRequired))
        {
            ValidateLineScenes(lines, sceneByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineSceneReferenceMatch))
        {
            ValidateLineSceneReferences(lines, sceneByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineDisplayTypeCheck))
        {
            ValidateLineDisplayTypes(lines, issues);
        }

        if (rules.Contains(BakeValidationRule.LineFlowTypeCheck))
        {
            ValidateLineFlowTypes(lines, lineLinks, lineByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineStatusCheck))
        {
            ValidateLineStatuses(lines, issues);
        }

        if (rules.Contains(BakeValidationRule.LineRedundant))
        {
            ValidateRedundantLines(scenes, lines, lineLinks, issues);
        }

        if (rules.Contains(BakeValidationRule.LineEndCheck))
        {
            ValidateLineEnds(lines, lineLinks, issues);
        }

        if (rules.Contains(BakeValidationRule.LineLinkSelfLoopCheck))
        {
            ValidateLineLinkSelfLoops(lineLinks, issues);
        }

        if (rules.Contains(BakeValidationRule.LineLinkSequenceCheck))
        {
            ValidateLineLinkSequences(lineLinks, issues);
        }

        if (rules.Contains(BakeValidationRule.ColorFormat))
        {
            ValidateColors(characters, scenes, lines, issues);
        }

        return issues;
    }

    private static void ValidateChapterTitles(KeyedTableData<ChapterInfo> chapters, List<BakeIssue> issues)
    {
        foreach (ChapterInfo chapter in chapters.Items)
        {
            if (string.IsNullOrWhiteSpace(chapter.Title))
            {
                issues.Add(Error(
                    EntityName("chapter", chapter.Id, chapter.Uid),
                    "章节标题为空。"));
            }
        }
    }

    private static void ValidateCharacterNames(KeyedTableData<CharacterInfo> characters, List<BakeIssue> issues)
    {
        foreach (CharacterInfo character in characters.Items)
        {
            if (string.IsNullOrWhiteSpace(character.Name))
            {
                issues.Add(Error(
                    EntityName("character", character.Id, character.Uid),
                    "角色名称为空。"));
            }
        }
    }

    private static void ValidateSceneChapters(KeyedTableData<SceneInfo> scenes, 
        Dictionary<long, ChapterInfo> chapterByUid, List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            string entity = EntityName("scene", scene.Id, scene.Uid);

            if (scene.ChapterUid is not long chapterUid)
            {
                issues.Add(Warning(entity, "场景章节归属为空。"));
                continue;
            }

            if (!chapterByUid.ContainsKey(chapterUid))
            {
                issues.Add(Error(entity, $"章节 {chapterUid} 不存在。"));
            }
        }
    }

    private static void ValidateSceneEntryLines(KeyedTableData<SceneInfo> scenes,
        Dictionary<long, LineInfo> lineByUid, List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            string entity = EntityName("scene", scene.Id, scene.Uid);

            if (scene.EntryLineUid is not long entryLineUid)
            {
                issues.Add(Error(entity, "场景入口台词为空。"));
                continue;
            }

            if (!lineByUid.ContainsKey(entryLineUid))
            {
                issues.Add(Error(entity, $"入口台词 {entryLineUid} 不存在。"));
            }
        }
    }

    private static void ValidateSceneEntryLineReferences(KeyedTableData<SceneInfo> scenes, 
        Dictionary<long, LineInfo> lineByUid, List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            if (scene.EntryLineUid is not long entryLineUid ||
                !lineByUid.TryGetValue(entryLineUid, out LineInfo? entryLine))
            {
                continue;
            }

            string entity = EntityName("scene", scene.Id, scene.Uid);

            if (entryLine.SceneUid != scene.Uid)
            {
                issues.Add(Error(entity, "入口台词不属于当前场景。"));
            }

            if (entryLine.ChapterUid != scene.ChapterUid)
            {
                issues.Add(Error(entity, "入口台词的章节与场景章节不一致。"));
            }
        }
    }

    private static void ValidateLineChapters(
        KeyedTableData<LineInfo> lines,
        Dictionary<long, ChapterInfo> chapterByUid,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            string entity = EntityName("line", line.Id, line.Uid);

            if (line.ChapterUid is not long chapterUid)
            {
                issues.Add(Warning(entity, "台词章节归属为空。"));
                continue;
            }

            if (!chapterByUid.ContainsKey(chapterUid))
            {
                issues.Add(Error(entity, $"章节 {chapterUid} 不存在。"));
            }
        }
    }

    private static void ValidateLineScenes(
        KeyedTableData<LineInfo> lines,
        Dictionary<long, SceneInfo> sceneByUid,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            string entity = EntityName("line", line.Id, line.Uid);

            if (line.SceneUid is not long sceneUid)
            {
                issues.Add(Warning(entity, "台词场景归属为空。"));
                continue;
            }

            if (!sceneByUid.ContainsKey(sceneUid))
            {
                issues.Add(Error(entity, $"场景 {sceneUid} 不存在。"));
            }
        }
    }

    private static void ValidateLineSceneReferences(
        KeyedTableData<LineInfo> lines,
        Dictionary<long, SceneInfo> sceneByUid,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            if (line.SceneUid is not long sceneUid ||
                !sceneByUid.TryGetValue(sceneUid, out SceneInfo? scene))
            {
                continue;
            }

            if (scene.ChapterUid != line.ChapterUid)
            {
                issues.Add(Error(
                    EntityName("line", line.Id, line.Uid),
                    "台词章节与所属场景章节不一致。"));
            }
        }
    }

    private static void ValidateLineDisplayTypes(
        KeyedTableData<LineInfo> lines,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            string entity = EntityName("line", line.Id, line.Uid);

            if (line.DisplayType == LineDisplayType.Option &&
                string.IsNullOrWhiteSpace(line.DefaultText))
            {
                issues.Add(Error(entity, "选项台词文本为空。"));
            }

            if (line.DisplayType is LineDisplayType.Stage or LineDisplayType.Event &&
                !string.IsNullOrWhiteSpace(line.DefaultText))
            {
                issues.Add(Warning(entity, "舞台/事件台词不应该填写文本。"));
            }

            if (line.DisplayType != LineDisplayType.Option)
            {
                if (!string.IsNullOrWhiteSpace(line.VisibleIf))
                {
                    issues.Add(Warning(entity, "visible_if 只适用于选项台词。"));
                }

                if (!string.IsNullOrWhiteSpace(line.EnabledIf))
                {
                    issues.Add(Warning(entity, "enabled_if 只适用于选项台词。"));
                }
            }
        }
    }

    private static void ValidateLineFlowTypes(
        KeyedTableData<LineInfo> lines,
        UidTableData<LineLinkInfo> lineLinks,
        Dictionary<long, LineInfo> lineByUid,
        List<BakeIssue> issues)
    {
        Dictionary<long, List<LineLinkInfo>> outgoing = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.FromLineUid is not long fromLineUid)
            {
                continue;
            }

            if (!outgoing.TryGetValue(fromLineUid, out List<LineLinkInfo>? links))
            {
                links = new List<LineLinkInfo>();
                outgoing[fromLineUid] = links;
            }

            links.Add(link);
        }

        foreach (LineInfo line in lines.Items)
        {
            string entity = EntityName("line", line.Id, line.Uid);
            outgoing.TryGetValue(line.Uid, out List<LineLinkInfo>? links);
            links ??= new List<LineLinkInfo>();

            switch (line.FlowType)
            {
                case LineFlowType.Next:
                    if (links.Count != 1)
                    {
                        issues.Add(Error(
                            entity,
                            $"next 需要恰好 1 条出边，当前 {links.Count} 条。"));
                    }

                    foreach (LineLinkInfo link in links)
                    {
                        ValidateFlowTarget(
                            entity,
                            line.FlowType,
                            link,
                            lineByUid,
                            issues);
                    }

                    break;

                case LineFlowType.Choice:
                case LineFlowType.Random:
                    if (links.Count < 1)
                    {
                        issues.Add(Error(
                            entity,
                            $"{line.FlowType.ToStorageValue()} 至少需要 1 条出边，当前 0 条。"));
                    }

                    foreach (LineLinkInfo link in links)
                    {
                        ValidateFlowTarget(
                            entity,
                            line.FlowType,
                            link,
                            lineByUid,
                            issues);
                    }

                    break;

                case LineFlowType.End:
                    if (links.Count != 0)
                    {
                        issues.Add(Error(
                            entity,
                            $"end 不能有出边，当前 {links.Count} 条。"));
                    }

                    break;
            }
        }
    }

    private static void ValidateFlowTarget(
        string entity,
        LineFlowType flowType,
        LineLinkInfo link,
        Dictionary<long, LineInfo> lineByUid,
        List<BakeIssue> issues)
    {
        if (link.ToLineUid is not long toLineUid)
        {
            issues.Add(Error(entity, "出边缺少目标台词。"));
            return;
        }

        if (!lineByUid.TryGetValue(toLineUid, out LineInfo? target))
        {
            issues.Add(Error(entity, $"出边目标台词 {toLineUid} 不存在。"));
            return;
        }

        if (flowType == LineFlowType.Next &&
            target.DisplayType == LineDisplayType.Option)
        {
            issues.Add(Error(entity, "next 的目标台词不能是选项。"));
        }

        if (flowType is LineFlowType.Choice or LineFlowType.Random &&
            target.DisplayType != LineDisplayType.Option)
        {
            issues.Add(Error(entity, "choice/random 的目标台词必须是选项。"));
        }
    }

    private static void ValidateLineStatuses(
        KeyedTableData<LineInfo> lines,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            if (line.Status != Status.Done)
            {
                issues.Add(Error(
                    EntityName("line", line.Id, line.Uid),
                    "台词状态不是完成。"));
            }
        }
    }

    private static void ValidateRedundantLines(
        KeyedTableData<SceneInfo> scenes,
        KeyedTableData<LineInfo> lines,
        UidTableData<LineLinkInfo> lineLinks,
        List<BakeIssue> issues)
    {
        Dictionary<long, List<long>> targetsByLine = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.FromLineUid is not long fromLineUid ||
                link.ToLineUid is not long toLineUid)
            {
                continue;
            }

            if (!targetsByLine.TryGetValue(fromLineUid, out List<long>? targets))
            {
                targets = new List<long>();
                targetsByLine[fromLineUid] = targets;
            }

            targets.Add(toLineUid);
        }

        foreach (SceneInfo scene in scenes.Items)
        {
            List<LineInfo> sceneLines = lines.Items
                .Where(line => line.SceneUid == scene.Uid)
                .ToList();

            if (sceneLines.Count == 0)
            {
                continue;
            }

            HashSet<long> reachable = new();

            if (scene.EntryLineUid is long entryLineUid)
            {
                Queue<long> queue = new();
                queue.Enqueue(entryLineUid);
                reachable.Add(entryLineUid);

                while (queue.Count > 0)
                {
                    long uid = queue.Dequeue();

                    if (!targetsByLine.TryGetValue(uid, out List<long>? targets))
                    {
                        continue;
                    }

                    foreach (long target in targets)
                    {
                        if (reachable.Add(target))
                        {
                            queue.Enqueue(target);
                        }
                    }
                }
            }

            foreach (LineInfo line in sceneLines)
            {
                if (!reachable.Contains(line.Uid))
                {
                    issues.Add(Warning(
                        EntityName("line", line.Id, line.Uid),
                        "台词不在场景入口台词的可达树中。"));
                }
            }
        }
    }

    private static void ValidateLineEnds(
        KeyedTableData<LineInfo> lines,
        UidTableData<LineLinkInfo> lineLinks,
        List<BakeIssue> issues)
    {
        Dictionary<long, List<long>> sourcesByTarget = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.FromLineUid is not long fromLineUid ||
                link.ToLineUid is not long toLineUid)
            {
                continue;
            }

            if (!sourcesByTarget.TryGetValue(toLineUid, out List<long>? sources))
            {
                sources = new List<long>();
                sourcesByTarget[toLineUid] = sources;
            }

            sources.Add(fromLineUid);
        }

        Queue<long> queue = new();
        HashSet<long> canReachEnd = new();

        foreach (LineInfo line in lines.Items)
        {
            if (line.FlowType == LineFlowType.End && canReachEnd.Add(line.Uid))
            {
                queue.Enqueue(line.Uid);
            }
        }

        while (queue.Count > 0)
        {
            long toLineUid = queue.Dequeue();

            if (!sourcesByTarget.TryGetValue(toLineUid, out List<long>? sources))
            {
                continue;
            }

            foreach (long fromLineUid in sources)
            {
                if (canReachEnd.Add(fromLineUid))
                {
                    queue.Enqueue(fromLineUid);
                }
            }
        }

        foreach (LineInfo line in lines.Items)
        {
            if (line.SceneUid is null)
            {
                continue;
            }

            if (!canReachEnd.Contains(line.Uid))
            {
                issues.Add(Error(
                    EntityName("line", line.Id, line.Uid),
                    "台词无法到达 end 台词。"));
            }
        }
    }

    private static void ValidateLineLinkSelfLoops(
        UidTableData<LineLinkInfo> lineLinks,
        List<BakeIssue> issues)
    {
        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.FromLineUid is long fromLineUid &&
                link.ToLineUid is long toLineUid &&
                fromLineUid == toLineUid)
            {
                issues.Add(Error(
                    EntityName("line_link", null, link.Uid),
                    "台词连线起点和终点相同。"));
            }
        }
    }

    private static void ValidateLineLinkSequences(
        UidTableData<LineLinkInfo> lineLinks,
        List<BakeIssue> issues)
    {
        Dictionary<long, List<LineLinkInfo>> linksByFrom = new();
        HashSet<(long FromLineUid, int Seq)> seen = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.Seq < 1)
            {
                issues.Add(Error(
                    EntityName("line_link", null, link.Uid),
                    "seq 必须大于等于 1。"));
            }

            if (link.FromLineUid is not long fromLineUid)
            {
                continue;
            }

            if (!linksByFrom.TryGetValue(fromLineUid, out List<LineLinkInfo>? links))
            {
                links = new List<LineLinkInfo>();
                linksByFrom[fromLineUid] = links;
            }

            links.Add(link);

            if (!seen.Add((fromLineUid, link.Seq)))
            {
                issues.Add(Error(
                    EntityName("line_link", null, link.Uid),
                    "同一 from_line 的 seq 重复。"));
            }
        }

        foreach (KeyValuePair<long, List<LineLinkInfo>> group in linksByFrom)
        {
            List<int> sequences = group.Value
                .Select(link => link.Seq)
                .Distinct()
                .OrderBy(seq => seq)
                .ToList();

            for (int i = 0; i < sequences.Count; i++)
            {
                if (sequences[i] != i + 1)
                {
                    issues.Add(Error(
                        EntityName("line_links", null, group.Key),
                        "台词连线 seq 必须从 1 开始连续递增。"));
                    break;
                }
            }
        }
    }

    private static void ValidateColors(
        KeyedTableData<CharacterInfo> characters,
        KeyedTableData<SceneInfo> scenes,
        KeyedTableData<LineInfo> lines,
        List<BakeIssue> issues)
    {
        foreach (CharacterInfo character in characters.Items)
        {
            ValidateColor(
                EntityName("character", character.Id, character.Uid),
                character.Color,
                issues);
        }

        foreach (SceneInfo scene in scenes.Items)
        {
            ValidateColor(
                EntityName("scene", scene.Id, scene.Uid),
                scene.Color,
                issues);
        }

        foreach (LineInfo line in lines.Items)
        {
            ValidateColor(
                EntityName("line", line.Id, line.Uid),
                line.Color,
                issues);
        }
    }

    private static void ValidateColor(
        string entity,
        string color,
        List<BakeIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return;
        }

        bool valid = color.Length == 7 &&
                     color[0] == '#' &&
                     color.Skip(1).All(Uri.IsHexDigit);

        if (!valid)
        {
            issues.Add(Error(entity, $"颜色格式无效：{color}，应为 #RRGGBB。"));
        }
    }

    private static string EntityName(string type, string? id, long uid)
    {
        return string.IsNullOrWhiteSpace(id)
            ? $"{type}:{uid}"
            : $"{type}:{id}";
    }

    private static BakeIssue Error(string entity, string message)
    {
        return new BakeIssue(BakeIssueSeverity.Error, entity, message);
    }

    private static BakeIssue Warning(string entity, string message)
    {
        return new BakeIssue(BakeIssueSeverity.Warning, entity, message);
    }
}
