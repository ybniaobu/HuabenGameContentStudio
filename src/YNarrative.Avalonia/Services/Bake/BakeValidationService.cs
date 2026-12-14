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
        UidTableData<SceneLinkInfo> sceneLinks = _projectSessionService.SceneLinkData;
        KeyedTableData<LineInfo> lines = _projectSessionService.LineData;
        UidTableData<LineLinkInfo> lineLinks = _projectSessionService.LineLinkData;

        Dictionary<long, ChapterInfo> chapterByUid = chapters.Items
            .GroupBy(chapter => chapter.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        Dictionary<long, CharacterInfo> characterByUid = characters.Items
            .GroupBy(character => character.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        Dictionary<long, SceneInfo> sceneByUid = scenes.Items
            .GroupBy(scene => scene.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        Dictionary<long, LineInfo> lineByUid = lines.Items
            .GroupBy(line => line.Uid)
            .ToDictionary(group => group.Key, group => group.First());

        if (rules.Contains(BakeValidationRule.DuplicateUid))
        {
            ValidateUniqueUids(chapters.Items, "chapters", issues);
            ValidateUniqueUids(characters.Items, "characters", issues);
            ValidateUniqueUids(scenes.Items, "scenes", issues);
            ValidateUniqueUids(sceneLinks.Items, "scene_links", issues);
            ValidateUniqueUids(lines.Items, "lines", issues);
            ValidateUniqueUids(lineLinks.Items, "line_links", issues);
        }

        if (rules.Contains(BakeValidationRule.DuplicateBusinessId))
        {
            ValidateUniqueBusinessIds(chapters.Items, "chapters", issues);
            ValidateUniqueBusinessIds(characters.Items, "characters", issues);
            ValidateUniqueBusinessIds(scenes.Items, "scenes", issues);
            ValidateUniqueBusinessIds(lines.Items, "lines", issues);
        }

        if (rules.Contains(BakeValidationRule.ProjectSettings))
        {
            ValidateProject(issues);
        }

        if (rules.Contains(BakeValidationRule.ChapterData))
        {
            ValidateChapters(chapters, issues);
        }

        if (rules.Contains(BakeValidationRule.CharacterData))
        {
            ValidateCharacters(characters, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneData))
        {
            ValidateScenes(scenes, chapterByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneEntryLine))
        {
            ValidateSceneEntryLines(scenes, lineByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.SceneLinks))
        {
            ValidateSceneLinks(sceneLinks, sceneByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.LineReferences))
        {
            ValidateLineReferences(
                lines,
                chapterByUid,
                characterByUid,
                sceneByUid,
                issues);
        }

        if (rules.Contains(BakeValidationRule.LineFlow))
        {
            ValidateLineFlow(lines, lineLinks, issues);
        }

        if (rules.Contains(BakeValidationRule.OptionFields))
        {
            ValidateOptionFields(lines, issues);
        }

        if (rules.Contains(BakeValidationRule.LineLinks))
        {
            ValidateLineLinks(lineLinks, lineByUid, issues);
        }

        if (rules.Contains(BakeValidationRule.Geometry))
        {
            ValidateGeometry(scenes, lines, issues);
        }

        if (rules.Contains(BakeValidationRule.ColorFormat))
        {
            ValidateColors(characters, scenes, lines, issues);
        }

        return issues;
    }

    private void ValidateProject(List<BakeIssue> issues)
    {
        if (_projectSessionService.ProjectData.Count == 0)
        {
            issues.Add(Error("project", "缺少项目记录。"));
            return;
        }

        ProjectInfo project = _projectSessionService.ProjectData[0];

        if (!project.SupportedLocales.Contains(project.DefaultLocale))
        {
            issues.Add(Error(
                "project",
                "默认语言不在支持语言列表中。"));
        }
    }

    private static void ValidateChapters(
        KeyedTableData<ChapterInfo> chapters,
        List<BakeIssue> issues)
    {
        foreach (ChapterInfo chapter in chapters.Items)
        {
            string entity = EntityName("chapter", chapter.Id, chapter.Uid);

            if (string.IsNullOrWhiteSpace(chapter.Id))
            {
                issues.Add(Error(entity, "章节业务 ID 为空。"));
            }

            if (string.IsNullOrWhiteSpace(chapter.Title))
            {
                issues.Add(Warning(entity, "章节标题为空。"));
            }
        }
    }

    private static void ValidateCharacters(
        KeyedTableData<CharacterInfo> characters,
        List<BakeIssue> issues)
    {
        foreach (CharacterInfo character in characters.Items)
        {
            string entity = EntityName("character", character.Id, character.Uid);

            if (string.IsNullOrWhiteSpace(character.Id))
            {
                issues.Add(Error(entity, "角色业务 ID 为空。"));
            }

            if (string.IsNullOrWhiteSpace(character.Name))
            {
                issues.Add(Warning(entity, "角色名称为空。"));
            }
        }
    }

    private static void ValidateScenes(
        KeyedTableData<SceneInfo> scenes,
        Dictionary<long, ChapterInfo> chapterByUid,
        List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            string entity = EntityName("scene", scene.Id, scene.Uid);

            if (string.IsNullOrWhiteSpace(scene.Id))
            {
                issues.Add(Error(entity, "场景业务 ID 为空。"));
            }

            if (string.IsNullOrWhiteSpace(scene.Title))
            {
                issues.Add(Warning(entity, "场景标题为空。"));
            }

            if (scene.ChapterUid is long chapterUid &&
                !chapterByUid.ContainsKey(chapterUid))
            {
                issues.Add(Error(entity, $"章节 {chapterUid} 不存在。"));
            }
        }
    }

    private static void ValidateSceneEntryLines(
        KeyedTableData<SceneInfo> scenes,
        Dictionary<long, LineInfo> lineByUid,
        List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            if (scene.EntryLine is not long entryLineUid)
            {
                continue;
            }

            string entity = EntityName("scene", scene.Id, scene.Uid);

            if (!lineByUid.TryGetValue(entryLineUid, out LineInfo? entryLine))
            {
                issues.Add(Error(entity, "入口台词不存在。"));
            }
            else if (entryLine.SceneUid != scene.Uid)
            {
                issues.Add(Error(entity, "入口台词不属于当前场景。"));
            }
        }
    }

    private static void ValidateSceneLinks(
        TableData<SceneLinkInfo> sceneLinks,
        Dictionary<long, SceneInfo> sceneByUid,
        List<BakeIssue> issues)
    {
        foreach (SceneLinkInfo link in sceneLinks.Items)
        {
            string entity = EntityName("scene_link", null, link.Uid);

            if (link.FromScene is not long fromUid ||
                link.ToScene is not long toUid)
            {
                issues.Add(Error(entity, "场景连线缺少起点或终点。"));
                continue;
            }

            if (fromUid == toUid)
            {
                issues.Add(Error(entity, "场景连线起点和终点相同。"));
            }

            bool hasFrom = sceneByUid.TryGetValue(fromUid, out SceneInfo? fromScene);
            bool hasTo = sceneByUid.TryGetValue(toUid, out SceneInfo? toScene);

            if (!hasFrom)
            {
                issues.Add(Error(entity, $"起点场景 {fromUid} 不存在。"));
            }

            if (!hasTo)
            {
                issues.Add(Error(entity, $"终点场景 {toUid} 不存在。"));
            }

            if (hasFrom && hasTo && fromScene!.ChapterUid != toScene!.ChapterUid)
            {
                issues.Add(Error(entity, "起点和终点场景不属于同一章节。"));
            }

            if (link.ChapterUid is long chapterUid &&
                hasFrom &&
                fromScene!.ChapterUid != chapterUid)
            {
                issues.Add(Error(entity, "场景连线章节与起点场景不一致。"));
            }
        }
    }

    private static void ValidateLineReferences(
        KeyedTableData<LineInfo> lines,
        Dictionary<long, ChapterInfo> chapterByUid,
        Dictionary<long, CharacterInfo> characterByUid,
        Dictionary<long, SceneInfo> sceneByUid,
        List<BakeIssue> issues)
    {
        foreach (LineInfo line in lines.Items)
        {
            string entity = EntityName("line", line.Id, line.Uid);

            if (line.SceneUid is not long sceneUid)
            {
                issues.Add(Error(entity, "台词没有所属场景。"));
            }
            else if (!sceneByUid.TryGetValue(sceneUid, out SceneInfo? scene))
            {
                issues.Add(Error(entity, $"所属场景 {sceneUid} 不存在。"));
            }
            else
            {
                if (line.ChapterUid is not long lineChapterUid)
                {
                    issues.Add(Error(entity, "台词没有所属章节。"));
                }
                else if (scene.ChapterUid != lineChapterUid)
                {
                    issues.Add(Error(entity, "台词章节与所属场景不一致。"));
                }
            }

            if (line.ChapterUid is long chapterUid &&
                !chapterByUid.ContainsKey(chapterUid))
            {
                issues.Add(Error(entity, $"章节 {chapterUid} 不存在。"));
            }

            if (line.CharacterUid is long characterUid &&
                !characterByUid.ContainsKey(characterUid))
            {
                issues.Add(Error(entity, $"角色 {characterUid} 不存在。"));
            }
        }
    }

    private static void ValidateLineFlow(
        KeyedTableData<LineInfo> lines,
        TableData<LineLinkInfo> lineLinks,
        List<BakeIssue> issues)
    {
        Dictionary<long, int> outgoingCounts = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            if (link.FromLine is long fromLineUid)
            {
                outgoingCounts[fromLineUid] =
                    outgoingCounts.GetValueOrDefault(fromLineUid) + 1;
            }
        }

        foreach (LineInfo line in lines.Items)
        {
            int count = outgoingCounts.GetValueOrDefault(line.Uid);
            string entity = EntityName("line", line.Id, line.Uid);

            switch (line.FlowType)
            {
                case LineFlowType.Next when count != 1:
                    issues.Add(Error(
                        entity,
                        $"next 需要恰好 1 条出边，当前 {count} 条。"));
                    break;

                case LineFlowType.Choice:
                case LineFlowType.Random when count < 2:
                    issues.Add(Error(
                        entity,
                        $"{line.FlowType.ToStorageValue()} 至少需要 2 条出边，当前 {count} 条。"));
                    break;

                case LineFlowType.End when count != 0:
                    issues.Add(Error(
                        entity,
                        $"end 不能有出边，当前 {count} 条。"));
                    break;
            }
        }
    }

    private static void ValidateOptionFields(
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

    private static void ValidateLineLinks(
        TableData<LineLinkInfo> lineLinks,
        Dictionary<long, LineInfo> lineByUid,
        List<BakeIssue> issues)
    {
        HashSet<(long FromLine, int Seq)> sequences = new();

        foreach (LineLinkInfo link in lineLinks.Items)
        {
            string entity = EntityName("line_link", null, link.Uid);

            if (link.FromLine is not long fromUid ||
                link.ToLine is not long toUid)
            {
                issues.Add(Error(entity, "台词连线缺少起点或终点。"));
                continue;
            }

            if (fromUid == toUid)
            {
                issues.Add(Error(entity, "台词连线起点和终点相同。"));
            }

            if (link.Seq < 1)
            {
                issues.Add(Error(entity, "seq 必须大于等于 1。"));
            }

            if (!sequences.Add((fromUid, link.Seq)))
            {
                issues.Add(Error(entity, "同一 from_line 的 seq 重复。"));
            }

            bool hasFrom = lineByUid.TryGetValue(fromUid, out LineInfo? fromLine);
            bool hasTo = lineByUid.TryGetValue(toUid, out LineInfo? toLine);

            if (!hasFrom)
            {
                issues.Add(Error(entity, $"起点台词 {fromUid} 不存在。"));
            }

            if (!hasTo)
            {
                issues.Add(Error(entity, $"终点台词 {toUid} 不存在。"));
            }

            if (hasFrom && hasTo && fromLine!.SceneUid != toLine!.SceneUid)
            {
                issues.Add(Error(entity, "起点和终点台词不属于同一场景。"));
            }

            if (link.SceneUid is long sceneUid &&
                hasFrom &&
                fromLine!.SceneUid != sceneUid)
            {
                issues.Add(Error(entity, "台词连线场景与起点台词不一致。"));
            }

            if (link.ChapterUid is long chapterUid &&
                hasFrom &&
                fromLine!.ChapterUid != chapterUid)
            {
                issues.Add(Error(entity, "台词连线章节与起点台词不一致。"));
            }
        }
    }

    private static void ValidateGeometry(
        KeyedTableData<SceneInfo> scenes,
        KeyedTableData<LineInfo> lines,
        List<BakeIssue> issues)
    {
        foreach (SceneInfo scene in scenes.Items)
        {
            if (!float.IsFinite(scene.PosX) || !float.IsFinite(scene.PosY))
            {
                issues.Add(Error(
                    EntityName("scene", scene.Id, scene.Uid),
                    "节点坐标不是有效数字。"));
            }
        }

        foreach (LineInfo line in lines.Items)
        {
            if (!float.IsFinite(line.PosX) || !float.IsFinite(line.PosY))
            {
                issues.Add(Error(
                    EntityName("line", line.Id, line.Uid),
                    "节点坐标不是有效数字。"));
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

    private static void ValidateUniqueUids<T>(IEnumerable<T> items, string table, List<BakeIssue> issues) 
        where T : IUidEntity
    {
        HashSet<long> uids = new();

        foreach (T item in items)
        {
            if (!uids.Add(item.Uid))
            {
                issues.Add(Error($"{table}:{item.Uid}", "UID 重复。"));
            }
        }
    }

    private static void ValidateUniqueBusinessIds<T>(IEnumerable<T> items, string table, List<BakeIssue> issues) 
        where T : IKeyedEntity
    {
        HashSet<string> ids = new(StringComparer.Ordinal);

        foreach (T item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                continue;
            }

            if (!ids.Add(item.Id))
            {
                issues.Add(Error($"{table}:{item.Id}", "业务 ID 重复。"));
            }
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

        bool validLength = color.Length is 4 or 7 or 9;
        bool validHex = color[0] == '#' &&
                        color.Skip(1).All(Uri.IsHexDigit);

        if (!validLength || !validHex)
        {
            issues.Add(Warning(entity, $"颜色格式无效：{color}"));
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
        return new BakeIssue(LogLevel.Error, entity, message);
    }

    private static BakeIssue Warning(string entity, string message)
    {
        return new BakeIssue(LogLevel.Warning, entity, message);
    }
}