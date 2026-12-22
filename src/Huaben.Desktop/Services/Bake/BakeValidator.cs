using System;
using System.Collections.Generic;
using System.Linq;
using Huaben.Desktop.Models;

namespace Huaben.Desktop.Services;

/// <summary>
/// 负责对项目数据进行烘焙前的验证。
/// </summary>
public static class BakeValidator
{
    public static IReadOnlyList<BakeIssue> Validate(ProjectSessionService projectSessionService, 
        IReadOnlySet<BakeValidationRule> rules)
    {
        List<BakeIssue> issues = new();

        KeyedTableData<ChapterInfo> chapterData = projectSessionService.ChapterData;
        KeyedTableData<CharacterInfo> characterData = projectSessionService.CharacterData;
        KeyedTableData<SceneInfo> sceneData = projectSessionService.SceneData;
        KeyedTableData<LineInfo> lineData = projectSessionService.LineData;
        UidTableData<LineLinkInfo> lineLinkData = projectSessionService.LineLinkData;

        if (rules.Contains(BakeValidationRule.ChapterTitleRequired))
        {
            ValidateChapterTitleRequired(issues, chapterData);
        }

        if (rules.Contains(BakeValidationRule.CharacterNameRequired))
        {
            ValidateCharacterNameRequired(issues, characterData);
        }

        if (rules.Contains(BakeValidationRule.CharacterUnused))
        {
            ValidateCharacterUnused(issues, characterData, lineData);
        }

        if (rules.Contains(BakeValidationRule.SceneChapterRequired))
        {
            ValidateSceneChapterRequired(issues, sceneData, chapterData);
        }

        if (rules.Contains(BakeValidationRule.SceneEntryLineRequired))
        {
            ValidateSceneEntryLineRequired(issues, sceneData, lineData);
        }

        if (rules.Contains(BakeValidationRule.SceneEntryLineReferenceMatch))
        {
            ValidateSceneEntryLineReferenceMatch(issues, sceneData, lineData);
        }

        if (rules.Contains(BakeValidationRule.LineChapterRequired))
        {
            ValidateLineChapterRequired(issues, lineData, chapterData);
        }

        if (rules.Contains(BakeValidationRule.LineSceneRequired))
        {
            ValidateLineSceneRequired(issues, lineData, sceneData);
        }

        if (rules.Contains(BakeValidationRule.LineSceneReferenceMatch))
        {
            ValidateLineSceneReferenceMatch(issues, lineData, sceneData);
        }

        if (rules.Contains(BakeValidationRule.LineDisplayTypeConsistency))
        {
            ValidateLineDisplayTypeConsistency(issues, lineData);
        }

        if (rules.Contains(BakeValidationRule.LineFlowTypeConsistency))
        {
            ValidateLineFlowTypeConsistency(issues, lineData, lineLinkData);
        }

        if (rules.Contains(BakeValidationRule.LineStatus))
        {
            ValidateLineStatus(issues, lineData);
        }

        if (rules.Contains(BakeValidationRule.LineGraphReachability))
        {
            ValidateLineGraphReachability(issues, sceneData, lineData, lineLinkData);
        }

        if (rules.Contains(BakeValidationRule.LineLinkSelfLoop))
        {
            ValidateLineLinkSelfLoop(issues, lineLinkData);
        }

        if (rules.Contains(BakeValidationRule.LineLinkSequence))
        {
            ValidateLineLinkSequence(issues, lineLinkData);
        }

        return issues;
    }

    private static void ValidateChapterTitleRequired(List<BakeIssue> issues, KeyedTableData<ChapterInfo> chapterData)
    {
        for (int i = 0; i < chapterData.Count; i++)
        {
            ChapterInfo chapter = chapterData[i];
            if (string.IsNullOrWhiteSpace(chapter.Title))
            {
                string entityInfo = EntityInfo("chapter", chapter.Id, chapter.Uid);
                issues.Add(BakeIssue.Error(entityInfo, "章节标题为空。"));
            }
        }
    }

    private static void ValidateCharacterNameRequired(List<BakeIssue> issues, KeyedTableData<CharacterInfo> characters)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            CharacterInfo character = characters[i];
            if (string.IsNullOrWhiteSpace(character.Name))
            {
                string entityInfo = EntityInfo("character", character.Id, character.Uid);
                issues.Add(BakeIssue.Error(entityInfo, "角色姓名为空。"));
            }
        }
    }

    private static void ValidateCharacterUnused(List<BakeIssue> issues,
        KeyedTableData<CharacterInfo> characterData, KeyedTableData<LineInfo> lineData)
    {
        HashSet<long> referencedCharacterUids = new();
        for (int i = 0; i < lineData.Count; i++)
        {
            long? characterUid = lineData[i].CharacterUid;
            if (characterUid is not null)
            {
                referencedCharacterUids.Add(characterUid.Value);
            }
        }

        for (int i = 0; i < characterData.Count; i++)
        {
            CharacterInfo character = characterData[i];
            if (referencedCharacterUids.Contains(character.Uid))
            {
                continue;
            }

            string entityInfo = EntityInfo("character", character.Id, character.Uid);
            issues.Add(BakeIssue.Warning(entityInfo, "角色未被任何台词引用，建议删除该角色。"));
        }
    }

    private static void ValidateSceneChapterRequired(List<BakeIssue> issues, 
        KeyedTableData<SceneInfo> sceneData, KeyedTableData<ChapterInfo> chapterData)
    {
        for (int i = 0; i < sceneData.Count; i++)
        {
            SceneInfo scene = sceneData[i];
            long? chapterUid = scene.ChapterUid;
            string entityInfo = EntityInfo("scene", scene.Id, scene.Uid);

            if (chapterUid is null)
            {
                issues.Add(BakeIssue.Warning(entityInfo, "场景所属章节为空。"));
                continue;
            }

            if (!chapterData.ContainsUid(chapterUid.Value))
            {
                issues.Add(BakeIssue.Error(entityInfo, $"场景所属章节 {scene.ChapterId} 不存在。"));
            }
        }
    }

    private static void ValidateSceneEntryLineRequired(List<BakeIssue> issues, 
        KeyedTableData<SceneInfo> sceneData, KeyedTableData<LineInfo> lineData)
    {
        for (int i = 0; i < sceneData.Count; i++)
        {
            SceneInfo scene = sceneData[i];
            long? entryLineUid = scene.EntryLineUid;
            string entityInfo = EntityInfo("scene", scene.Id, scene.Uid);

            if (entryLineUid is null)
            {
                issues.Add(BakeIssue.Error(entityInfo, "场景入口台词为空。"));
                continue;
            }

            if (!lineData.ContainsUid(entryLineUid.Value))
            {
                issues.Add(BakeIssue.Error(entityInfo, $"场景入口台词 {scene.EntryLineId} 不存在。"));
            }
        }
    }

    private static void ValidateSceneEntryLineReferenceMatch(List<BakeIssue> issues, 
        KeyedTableData<SceneInfo> sceneData, KeyedTableData<LineInfo> lineData)
    {
        for (int i = 0; i < sceneData.Count; i++)
        {
            SceneInfo scene = sceneData[i];
            long? entryLineUid = scene.EntryLineUid;
            
            if (entryLineUid is null || !lineData.TryGetByUid(entryLineUid.Value, out LineInfo? entryLine))
            {
                continue;
            }

            string entityInfo = EntityInfo("scene", scene.Id, scene.Uid);

            if (entryLine?.SceneUid != scene.Uid)
            {
                issues.Add(BakeIssue.Error(entityInfo, "场景入口台词不属于当前场景。"));
            }

            if (entryLine?.ChapterUid != scene.ChapterUid)
            {
                issues.Add(BakeIssue.Error(entityInfo, "场景入口台词的章节与场景章节不一致。"));
            }
        }
    }

    private static void ValidateLineChapterRequired(List<BakeIssue> issues,
        KeyedTableData<LineInfo> lineData, KeyedTableData<ChapterInfo> chapterData)
    {
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            long? chapterUid = line.ChapterUid;
            string entityInfo = EntityInfo("line", line.Id, line.Uid);

            if (chapterUid is null)
            {
                issues.Add(BakeIssue.Warning(entityInfo, "台词所属章节为空。"));
                continue;
            }

            if (!chapterData.ContainsUid(chapterUid.Value))
            {
                issues.Add(BakeIssue.Error(entityInfo, $"台词所属章节 {line.ChapterId} 不存在。"));
            }
        }
    }

    private static void ValidateLineSceneRequired(List<BakeIssue> issues,
        KeyedTableData<LineInfo> lineData, KeyedTableData<SceneInfo> sceneData)
    {
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            long? sceneUid = line.SceneUid;
            string entityInfo = EntityInfo("line", line.Id, line.Uid);

            if (sceneUid is null)
            {
                issues.Add(BakeIssue.Warning(entityInfo, "台词所属场景为空。"));
                continue;
            }

            if (!sceneData.ContainsUid(sceneUid.Value))
            {
                issues.Add(BakeIssue.Error(entityInfo, $"台词所属场景 {line.SceneId} 不存在。"));
            }
        }
    }

    private static void ValidateLineSceneReferenceMatch(List<BakeIssue> issues,
        KeyedTableData<LineInfo> lineData, KeyedTableData<SceneInfo> sceneData)
    {
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            long? sceneUid = line.SceneUid;
            
            if (sceneUid is null || !sceneData.TryGetByUid(sceneUid.Value, out SceneInfo? scene))
            {
                continue;
            }
            
            string entityInfo = EntityInfo("line", line.Id, line.Uid);

            if (scene?.ChapterUid != line.ChapterUid)
            {
                issues.Add(BakeIssue.Error(entityInfo, "台词所属场景的章节与所属章节不一致。"));
            }
        }
    }

    private static void ValidateLineDisplayTypeConsistency(List<BakeIssue> issues, KeyedTableData<LineInfo> lineData)
    {
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            string entityInfo = EntityInfo("line", line.Id, line.Uid);
            bool hasText = !string.IsNullOrWhiteSpace(line.DefaultText);

            if (line.DisplayType == LineDisplayType.Option && !hasText)
            {
                issues.Add(BakeIssue.Error(entityInfo, "选项台词文本为空。"));
            }

            if (line.DisplayType is LineDisplayType.Stage or LineDisplayType.Event && hasText)
            {
                issues.Add(BakeIssue.Warning(entityInfo, "舞台/事件台词的文本无效。"));
            }

            if (line.DisplayType != LineDisplayType.Option)
            {
                if (!string.IsNullOrWhiteSpace(line.VisibleIf))
                {
                    issues.Add(BakeIssue.Warning(entityInfo, "visible_if 只适用于选项台词。"));
                }

                if (!string.IsNullOrWhiteSpace(line.EnabledIf))
                {
                    issues.Add(BakeIssue.Warning(entityInfo, "enabled_if 只适用于选项台词。"));
                }
            }
            
            if (line.DisplayType is LineDisplayType.Comment && line.FlowType != LineFlowType.Comment)
            {
                issues.Add(BakeIssue.Warning(entityInfo, "注释台词的流向类型应为 comment。"));
            }
        }
    }

    private static void ValidateLineFlowTypeConsistency(List<BakeIssue> issues,
        KeyedTableData<LineInfo> lineData, UidTableData<LineLinkInfo> lineLinkData)
    {
        // 构建临时邻接字典
        Dictionary<long, List<LineLinkInfo>> adjDict = new();

        for (int i = 0; i < lineLinkData.Count; i++)
        {
            LineLinkInfo link = lineLinkData[i];
            long? fromLineUid = link.FromLineUid;
            if (fromLineUid is null)
            {
                continue;
            }

            if (!adjDict.TryGetValue(fromLineUid.Value, out List<LineLinkInfo>? links))
            {
                links = new List<LineLinkInfo>();
                adjDict.Add(fromLineUid.Value, links);
            }

            links.Add(link);
        }

        // 验证每条台词的流向类型的逻辑一致性
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            string entityInfo = EntityInfo("line", line.Id, line.Uid);
            adjDict.TryGetValue(line.Uid, out List<LineLinkInfo>? links);
            links ??= new List<LineLinkInfo>();

            switch (line.FlowType)
            {
                case LineFlowType.Next:
                    if (links.Count != 1)
                    {
                        issues.Add(BakeIssue.Error(entityInfo, 
                            $"台词流向类型 {line.FlowType.ToDisplayName()} 需要恰好 1 条出边，当前 {links.Count} 条。"));
                    }

                    foreach (LineLinkInfo link in links)
                    {
                        ValidateFlowTarget(issues, entityInfo, line.FlowType, link, lineData);
                    }

                    break;

                case LineFlowType.Choice:
                case LineFlowType.Random:
                    if (links.Count < 1)
                    {
                        issues.Add(BakeIssue.Error(entityInfo, 
                            $"台词流向类型 {line.FlowType.ToDisplayName()} 至少需要 1 条出边，当前 0 条。"));
                    }

                    foreach (LineLinkInfo link in links)
                    {
                        ValidateFlowTarget(issues, entityInfo, line.FlowType, link, lineData);
                    }

                    break;

                case LineFlowType.End:
                    if (links.Count != 0)
                    {
                        issues.Add(BakeIssue.Error(entityInfo,
                            $"台词流向类型 {line.FlowType.ToDisplayName()} 不能有出边，当前 {links.Count} 条。"));
                    }
                    
                    break;
                
                case LineFlowType.Comment:
                    if (line.DisplayType != LineDisplayType.Comment)
                    {
                        issues.Add(BakeIssue.Warning(entityInfo, "流向类型为 comment 的台词应为注释台词。"));
                    }

                    break;
            }
        }
    }

    private static void ValidateFlowTarget(List<BakeIssue> issues, string entityInfo, LineFlowType flowType, 
        LineLinkInfo link, KeyedTableData<LineInfo> lineData)
    {
        long? toLineUid = link.ToLineUid;
        if (toLineUid is null)
        {
            issues.Add(BakeIssue.Error(entityInfo, $"台词出边 {link.Uid} 缺少目标台词。"));
            return;
        }

        if (!lineData.TryGetByUid(toLineUid.Value, out LineInfo? target))
        {
            issues.Add(BakeIssue.Error(entityInfo, $"台词出边 {link.Uid} 的目标台词 {link.ToLineId} 不存在。"));
            return;
        }

        if (flowType == LineFlowType.Next && target?.DisplayType == LineDisplayType.Option)
        {
            issues.Add(BakeIssue.Error(entityInfo, $"台词流向类型 next 的目标台词 {link.ToLineId} 不能是选项。"));
        }

        if (flowType is LineFlowType.Choice or LineFlowType.Random && target?.DisplayType != LineDisplayType.Option)
        {
            issues.Add(BakeIssue.Error(entityInfo, $"台词流向类型 choice/random 的目标台词 {link.ToLineId} 必须是选项。"));
        }
    }

    private static void ValidateLineStatus(List<BakeIssue> issues, KeyedTableData<LineInfo> lineData)
    {
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            if (line.Status != Status.Done)
            {
                string entityInfo = EntityInfo("line", line.Id, line.Uid);
                issues.Add(BakeIssue.Warning(entityInfo, "台词的状态不是已完成。"));
            }
        }
    }

    private static void ValidateLineGraphReachability(List<BakeIssue> issues, 
        KeyedTableData<SceneInfo> sceneData, KeyedTableData<LineInfo> lineData, UidTableData<LineLinkInfo> lineLinkData)
    {
        // 构建临时邻接字典
        Dictionary<long, List<long>> adjDict = new();

        for (int i = 0; i < lineLinkData.Count; i++)
        {
            LineLinkInfo link = lineLinkData[i];
            long? fromLineUid = link.FromLineUid;
            long? toLineUid = link.ToLineUid;
            if (fromLineUid is null || toLineUid is null)
            {
                continue;
            }
            
            if (lineData[fromLineUid.Value].DisplayType == LineDisplayType.Comment || 
                lineData[fromLineUid.Value].FlowType == LineFlowType.Comment ||
                lineData[toLineUid.Value].DisplayType == LineDisplayType.Comment ||
                lineData[toLineUid.Value].FlowType == LineFlowType.Comment)
            {
                continue; // 如果台词是注释类型，则无需检查可达性，从邻接字典中排除注释台词的连线
            }

            if (!adjDict.TryGetValue(fromLineUid.Value, out List<long>? targets))
            {
                targets = new List<long>();
                adjDict.Add(fromLineUid.Value, targets);
            }

            targets.Add(toLineUid.Value);
        }

        // 构建每个场景的台词集合，以免每次都遍历整个台词表构建当前场景的台词集合
        Dictionary<long, List<LineInfo>> linesBySceneUid = new();
        for (int i = 0; i < lineData.Count; i++)
        {
            LineInfo line = lineData[i];
            if (line.SceneUid is null)
            {
                continue;
            }

            if (!linesBySceneUid.TryGetValue(line.SceneUid.Value, out List<LineInfo>? sceneLines))
            {
                sceneLines = new List<LineInfo>();
                linesBySceneUid.Add(line.SceneUid.Value, sceneLines);
            }

            sceneLines.Add(line);
        }
        
        // 检查每个场景的多余台词
        for (int i = 0; i < sceneData.Count; i++)
        {
            SceneInfo scene = sceneData[i];
            
            if (!linesBySceneUid.TryGetValue(scene.Uid, out List<LineInfo>? sceneLines) || sceneLines.Count == 0)
            {
                continue; // 如果场景没有台词，则无需检查可达性
            }
            
            long? entryLineUid = scene.EntryLineUid;
            if (entryLineUid is null || !lineData.ContainsUid(entryLineUid.Value))
            {
                continue; // 如果入口台词不存在，则无法进行可达性检查
            }
            
            // 使用 BFS 找出从入口台词可达的所有台词
            HashSet<long> reachable = new();
            Stack<long> stack = new();
            bool hasReachableEnd = false;
            stack.Push(entryLineUid.Value);
            reachable.Add(entryLineUid.Value);

            while (stack.Count > 0)
            {
                long uid = stack.Pop();

                if (!adjDict.TryGetValue(uid, out List<long>? targets)) // 如果当前台词没有出边
                { 
                    if (!lineData.TryGetByUid(uid, out LineInfo? line))
                    {
                        continue; // 当前台词不存在，LineFlowTypeConsistency 会处理的
                    }
                    
                    if (line!.FlowType != LineFlowType.End)
                    {
                        string entityInfo = EntityInfo("line", line.Id, uid);
                        issues.Add(BakeIssue.Error(entityInfo, "该台词为台词树的最终节点之一，但流向类型不是结束。"));
                    }
                    else
                    {
                        hasReachableEnd = true;
                    }
                    continue;
                }
                
                foreach (long target in targets)
                {
                    if (reachable.Add(target))
                    {
                        stack.Push(target);
                    }
                }
            }
            
            // 检查场景中的每条台词是否在可达集合中
            foreach (LineInfo line in sceneLines)
            {
                if (!reachable.Contains(line.Uid))
                {
                    string entityInfo = EntityInfo("line", line.Id, line.Uid);
                    issues.Add(BakeIssue.Warning(entityInfo, "台词不在场景入口台词的可达树中。"));
                }
            }
            
            if (!hasReachableEnd)
            {
                string entityInfo = EntityInfo("scene", scene.Id, scene.Uid);
                issues.Add(BakeIssue.Error(entityInfo, "入口台词无法到达流向类型为“结束”的台词。"));
            }
        }
    }

    private static void ValidateLineLinkSelfLoop(List<BakeIssue> issues, UidTableData<LineLinkInfo> lineLinkData)
    {
        for (int i = 0; i < lineLinkData.Count; i++)
        {
            LineLinkInfo link = lineLinkData[i];
            if (link is {FromLineUid : long fromLineUid, ToLineUid : long toLineUid} && fromLineUid == toLineUid)
            {
                string entityInfo = EntityInfo("line_link", null, link.Uid);
                issues.Add(BakeIssue.Error(entityInfo, "台词连线起点和终点相同。"));
            }
        }
    }

    private static void ValidateLineLinkSequence(List<BakeIssue> issues, UidTableData<LineLinkInfo> lineLinkData)
    {
        var links = lineLinkData.Items
            .Where(link => link.FromLineUid is not null)
            .OrderBy(link => link.FromLineUid!.Value)
            .ThenBy(link => link.Seq);

        long currentFrom = -1;
        int expected = 1;
        
        foreach (LineLinkInfo link in links)
        {
            bool changed = currentFrom != link.FromLineUid!.Value;
            currentFrom = link.FromLineUid!.Value;
            
            if (changed) expected = 1;
            
            if (link.Seq != expected)
            {
                string entityInfo = EntityInfo("line_link", null, link.Uid);
                issues.Add(BakeIssue.Error(entityInfo, $"台词连线顺序必须从 1 开始连续且唯一，期望 {expected}，实际 {link.Seq}。"));
            }
            expected++;
        }
    }

    private static string EntityInfo(string type, string? id, long uid)
    {
        return string.IsNullOrWhiteSpace(id)
            ? $"{type}-{uid}"
            : $"{type}-{id}";
    }
}
