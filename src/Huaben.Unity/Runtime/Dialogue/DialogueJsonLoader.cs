using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 读取编辑器烘焙的 JSON 产物。
    /// 全局数据只加载一次，章节数据按需调用 TryLoadChapter 加载。
    /// 加载或校验失败通过返回值与 error 报告，不抛自定义异常。
    /// </summary>
    public static class DialogueJsonLoader
    {
        public const string GlobalFileName = "dialogue_global.json";

        public static bool TryLoadGlobal(string directoryPath, out DialogueGlobal global, out string error)
        {
            return TryLoadGlobalCore(directoryPath, null, out global, out error);
        }

        public static bool TryLoadGlobal(
            string directoryPath,
            Locale locale,
            out DialogueGlobal global,
            out string error)
        {
            return TryLoadGlobalCore(directoryPath, locale, out global, out error);
        }

        private static bool TryLoadGlobalCore(
            string directoryPath,
            Locale? locale,
            out DialogueGlobal global,
            out string error)
        {
            global = null;
            error = null;

            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                error = "产物目录不能为空。";
                return false;
            }

            try
            {
                string fullDirectory = Path.GetFullPath(directoryPath);
                string globalPath = Path.Combine(fullDirectory, GlobalFileName);
                if (!File.Exists(globalPath))
                {
                    error = "找不到全局产物：" + globalPath;
                    return false;
                }

                string json = File.ReadAllText(globalPath, Encoding.UTF8);
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        error = GlobalFileName + " 顶层必须是对象。";
                        return false;
                    }

                    LoadContext context = new LoadContext();
                    global = ReadGlobal(context, root, locale);
                    if (global == null)
                    {
                        error = context.Error ?? "加载全局产物失败。";
                        return false;
                    }

                    return true;
                }
            }
            catch (JsonException exception)
            {
                error = GlobalFileName + " 不是合法 JSON：" + exception.Message;
                return false;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>
        /// 加载一章的 dialogue_{chapterId}.json。
        /// chapterKey 可以是章节业务 ID（如 ch01），也可以是章节 UID。
        /// </summary>
        public static bool TryLoadChapter(
            string directoryPath,
            DialogueGlobal global,
            string chapterKey,
            Locale locale,
            Locale fallbackLocale,
            out DialogueGraph graph,
            out string error)
        {
            graph = null;
            error = null;

            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                error = "产物目录不能为空。";
                return false;
            }
            if (global == null)
            {
                error = "DialogueGlobal 不能为空。";
                return false;
            }
            if (string.IsNullOrWhiteSpace(chapterKey))
            {
                error = "章节 ID 或 UID 不能为空。";
                return false;
            }

            try
            {
                string fullDirectory = Path.GetFullPath(directoryPath);
                LoadContext context = new LoadContext();
                ChapterInfo chapter = FindChapter(context, global, chapterKey);
                if (chapter == null)
                {
                    error = context.Error;
                    return false;
                }

                string fileName = "dialogue_" + chapter.Id + ".json";
                string chapterPath = Path.Combine(fullDirectory, fileName);
                if (!File.Exists(chapterPath))
                {
                    error = "找不到章节产物：" + chapterPath;
                    return false;
                }

                string json = File.ReadAllText(chapterPath, Encoding.UTF8);
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        error = fileName + " 顶层必须是对象。";
                        return false;
                    }

                    string chapterUidRaw = RequireString(context, root, "chapter_uid", fileName);
                    string chapterId = RequireString(context, root, "chapter_id", fileName);
                    if (context.HasError)
                    {
                        error = context.Error;
                        return false;
                    }

                    if (!TryParseUid(chapterUidRaw, out long chapterUid))
                    {
                        error = $"{fileName}：chapter_uid 不是合法的 UID：{chapterUidRaw}。";
                        return false;
                    }
                    if (chapterUid != chapter.Uid)
                    {
                        error = $"{fileName}：chapter_uid 与全局产物不一致，期望 {chapter.Uid}，实际 {chapterUidRaw}。";
                        return false;
                    }
                    if (!string.Equals(chapterId, chapter.Id, StringComparison.Ordinal))
                    {
                        error = $"{fileName}：chapter_id 与全局产物不一致，期望 {chapter.Id}，实际 {chapterId}。";
                        return false;
                    }

                    graph = ReadGraph(context, root, chapter, global, fileName, locale, fallbackLocale);
                    if (graph == null)
                    {
                        error = context.Error ?? "加载章节产物失败。";
                        return false;
                    }

                    return true;
                }
            }
            catch (JsonException exception)
            {
                error = "章节产物不是合法 JSON：" + exception.Message;
                return false;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static DialogueGlobal ReadGlobal(LoadContext context, JsonElement root, Locale? locale)
        {
            ProjectInfo project = ReadProject(context, root, GlobalFileName);
            if (project == null)
                return null;

            Locale selectedLocale = locale ?? project.DefaultLocale;

            Dictionary<long, CharacterInfo> characters =
                ReadCharacters(context, root, GlobalFileName, selectedLocale, project);
            if (characters == null)
                return null;

            Dictionary<long, ChapterInfo> chapters =
                ReadChapters(context, root, GlobalFileName, selectedLocale, project);
            if (chapters == null)
                return null;

            if (!EnsureCollectionEmpty(context, root, "variables", GlobalFileName) ||
                !EnsureCollectionEmpty(context, root, "conditions", GlobalFileName) ||
                !EnsureCollectionEmpty(context, root, "effects", GlobalFileName))
            {
                return null;
            }

            return new DialogueGlobal(
                project,
                new ReadOnlyDictionary<long, CharacterInfo>(characters),
                new ReadOnlyDictionary<long, ChapterInfo>(chapters));
        }

        private static ProjectInfo ReadProject(LoadContext context, JsonElement root, string source)
        {
            string path = source + ".project";
            if (!TryGetObjectProperty(context, root, "project", source, out JsonElement element))
                return null;

            ProjectInfo project = new ProjectInfo();
            project.Name = RequireString(context, element, "name", path);
            project.Author = RequireString(context, element, "author", path);
            project.Version = RequireString(context, element, "version", path);
            string defaultLocaleRaw = RequireString(context, element, "default_locale", path);
            string fallbackLocaleRaw = RequireString(context, element, "fallback_locale", path);
            project.OutputFormat = RequireString(context, element, "output_format", path);
            project.RuntimeLayout = RequireString(context, element, "runtime_layout", path);
            project.BinaryLayout = RequireString(context, element, "binary_layout", path);
            if (context.HasError)
                return null;

            if (string.IsNullOrWhiteSpace(defaultLocaleRaw))
            {
                context.Fail(path + "：default_locale 不能为空。");
                return null;
            }
            if (!LocaleExtensions.TryParse(defaultLocaleRaw, out Locale defaultLocale))
            {
                context.Fail(path + "：不支持的 default_locale：" + defaultLocaleRaw);
                return null;
            }
            if (string.IsNullOrWhiteSpace(fallbackLocaleRaw))
            {
                context.Fail(path + "：fallback_locale 不能为空。");
                return null;
            }
            if (!LocaleExtensions.TryParse(fallbackLocaleRaw, out Locale fallbackLocale))
            {
                context.Fail(path + "：不支持的 fallback_locale：" + fallbackLocaleRaw);
                return null;
            }

            project.DefaultLocale = defaultLocale;
            project.FallbackLocale = fallbackLocale;
            if (!string.Equals(project.OutputFormat, "json", StringComparison.Ordinal))
            {
                context.Fail(path + "：当前加载器只支持 json 产物。");
                return null;
            }

            return project;
        }

        private static Dictionary<long, CharacterInfo> ReadCharacters(
            LoadContext context,
            JsonElement root,
            string source,
            Locale locale,
            ProjectInfo project)
        {
            if (!TryGetObjectProperty(context, root, "characters", source, out JsonElement charactersElement))
                return null;

            Dictionary<long, CharacterInfo> characters =
                new Dictionary<long, CharacterInfo>();
            HashSet<string> businessIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (JsonProperty property in charactersElement.EnumerateObject())
            {
                string rawUid = property.Name;
                string path = source + ".characters." + rawUid;
                if (string.IsNullOrEmpty(rawUid))
                {
                    context.Fail(path + "：角色 UID 不能为空。");
                    return null;
                }
                if (!TryParseUid(rawUid, out long uid))
                {
                    context.Fail(path + "：角色 UID 不是合法的正整数：" + rawUid);
                    return null;
                }
                if (characters.ContainsKey(uid))
                {
                    context.Fail(path + "：角色 UID 重复。");
                    return null;
                }
                if (!TryReadObject(context, property.Value, path, out JsonElement element))
                    return null;

                string id = RequireString(context, element, "id", path);
                if (context.HasError)
                    return null;
                if (string.IsNullOrEmpty(id))
                {
                    context.Fail(path + "：角色业务 ID 不能为空。");
                    return null;
                }
                if (!businessIds.Add(id))
                {
                    context.Fail(path + "：角色业务 ID 重复：" + id);
                    return null;
                }

                CharacterInfo character = new CharacterInfo();
                character.Uid = uid;
                character.Id = id;
                character.Name = ReadLocalizedText(
                    context, element, "name", path, locale, project.FallbackLocale, project.DefaultLocale);
                if (context.HasError)
                    return null;
                character.Portrait = ReadOptionalString(context, element, "portrait", path);
                if (context.HasError)
                    return null;
                character.Color = ReadOptionalString(context, element, "color", path);
                if (context.HasError)
                    return null;

                string typeValue = RequireString(context, element, "type", path);
                if (context.HasError)
                    return null;
                if (!TryParseCharacterType(typeValue, out CharacterType type))
                {
                    context.Fail(path + "：不支持的角色类型：" + typeValue);
                    return null;
                }
                character.Type = type;
                characters.Add(uid, character);
            }

            return characters;
        }

        private static Dictionary<long, ChapterInfo> ReadChapters(
            LoadContext context,
            JsonElement root,
            string source,
            Locale locale,
            ProjectInfo project)
        {
            if (!TryGetObjectProperty(context, root, "chapters", source, out JsonElement chaptersElement))
                return null;

            Dictionary<long, ChapterInfo> chapters =
                new Dictionary<long, ChapterInfo>();
            HashSet<string> businessIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (JsonProperty property in chaptersElement.EnumerateObject())
            {
                string rawUid = property.Name;
                string path = source + ".chapters." + rawUid;
                if (string.IsNullOrEmpty(rawUid))
                {
                    context.Fail(path + "：章节 UID 不能为空。");
                    return null;
                }
                if (!TryParseUid(rawUid, out long uid))
                {
                    context.Fail(path + "：章节 UID 不是合法的正整数：" + rawUid);
                    return null;
                }
                if (chapters.ContainsKey(uid))
                {
                    context.Fail(path + "：章节 UID 重复。");
                    return null;
                }
                if (!TryReadObject(context, property.Value, path, out JsonElement element))
                    return null;

                string id = RequireString(context, element, "id", path);
                if (context.HasError)
                    return null;
                if (string.IsNullOrEmpty(id))
                {
                    context.Fail(path + "：章节业务 ID 不能为空。");
                    return null;
                }
                if (!businessIds.Add(id))
                {
                    context.Fail(path + "：章节业务 ID 重复：" + id);
                    return null;
                }

                ChapterInfo chapter = new ChapterInfo();
                chapter.Uid = uid;
                chapter.Id = id;
                chapter.Title = ReadLocalizedText(
                    context, element, "title", path, locale, project.FallbackLocale, project.DefaultLocale);
                if (context.HasError)
                    return null;

                chapters.Add(uid, chapter);
            }

            return chapters;
        }

        private static DialogueGraph ReadGraph(
            LoadContext context,
            JsonElement root,
            ChapterInfo chapter,
            DialogueGlobal global,
            string source,
            Locale locale,
            Locale fallbackLocale)
        {
            ProjectInfo project = global.Project;
            if (project == null)
            {
                context.Fail("全局项目数据为空。");
                return null;
            }

            Locale defaultLocale = project.DefaultLocale;

            if (!TryGetObjectProperty(context, root, "lines", source, out JsonElement linesElement))
                return null;

            List<LineInfo> lines = new List<LineInfo>();
            HashSet<long> lineUids = new HashSet<long>();
            HashSet<string> lineIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (JsonProperty property in linesElement.EnumerateObject())
            {
                string rawUid = property.Name;
                string path = source + ".lines." + rawUid;
                if (string.IsNullOrEmpty(rawUid))
                {
                    context.Fail(path + "：台词 UID 不能为空。");
                    return null;
                }
                if (!TryParseUid(rawUid, out long uid))
                {
                    context.Fail(path + "：台词 UID 不是合法的正整数：" + rawUid);
                    return null;
                }
                if (!TryReadObject(context, property.Value, path, out JsonElement element))
                    return null;

                string id = RequireString(context, element, "id", path);
                if (context.HasError)
                    return null;
                if (string.IsNullOrEmpty(id))
                {
                    context.Fail(path + "：台词业务 ID 不能为空。");
                    return null;
                }
                if (!lineUids.Add(uid))
                {
                    context.Fail(path + "：台词 UID 重复。");
                    return null;
                }
                if (!lineIds.Add(id))
                {
                    context.Fail(path + "：台词业务 ID 重复：" + id);
                    return null;
                }

                string characterUidRaw = ReadOptionalString(context, element, "character_uid", path);
                if (context.HasError)
                    return null;
                long? characterUid = null;
                if (!string.IsNullOrEmpty(characterUidRaw))
                {
                    if (!TryParseUid(characterUidRaw, out long parsedCharacterUid))
                    {
                        context.Fail(path + "：character_uid 不是合法的 UID：" + characterUidRaw);
                        return null;
                    }
                    if (!global.CharactersByUid.ContainsKey(parsedCharacterUid))
                    {
                        context.Fail(path + "：character_uid 不存在：" + characterUidRaw);
                        return null;
                    }
                    characterUid = parsedCharacterUid;
                }

                string displayRaw = RequireString(context, element, "display_type", path);
                if (context.HasError)
                    return null;
                if (!TryParseLineDisplayType(displayRaw, out LineDisplayType displayType))
                {
                    context.Fail(path + "：不支持的 display_type：" + displayRaw);
                    return null;
                }

                string flowRaw = RequireString(context, element, "flow_type", path);
                if (context.HasError)
                    return null;
                if (!TryParseLineFlowType(flowRaw, out LineFlowType flowType))
                {
                    context.Fail(path + "：不支持的 flow_type：" + flowRaw);
                    return null;
                }

                bool once = RequireBool(context, element, "once", path);
                if (context.HasError)
                    return null;

                string visibleIf = ReadOptionalString(context, element, "visible_if", path);
                if (context.HasError)
                    return null;
                string enabledIf = ReadOptionalString(context, element, "enabled_if", path);
                if (context.HasError)
                    return null;

                string text = ReadLocalizedText(
                    context, element, "texts", path, locale, fallbackLocale, defaultLocale);
                if (context.HasError)
                    return null;

                LineInfo line = new LineInfo();
                line.Uid = uid;
                line.Id = id;
                line.CharacterUid = characterUid;
                line.DisplayType = displayType;
                line.FlowType = flowType;
                line.Once = once;
                line.VisibleIf = visibleIf;
                line.EnabledIf = enabledIf;
                line.Text = text;
                lines.Add(line);
            }

            lines.Sort(delegate(LineInfo left, LineInfo right)
            {
                int result = string.CompareOrdinal(left.Id, right.Id);
                return result != 0 ? result : left.Uid.CompareTo(right.Uid);
            });

            Dictionary<long, int> indexByUid =
                new Dictionary<long, int>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
                indexByUid.Add(lines[i].Uid, i);

            if (!TryGetObjectProperty(context, root, "scenes", source, out JsonElement scenesElement))
                return null;

            List<SceneInfo> scenes = new List<SceneInfo>();
            HashSet<long> sceneUids = new HashSet<long>();
            HashSet<string> sceneIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (JsonProperty property in scenesElement.EnumerateObject())
            {
                string rawUid = property.Name;
                string path = source + ".scenes." + rawUid;
                if (string.IsNullOrEmpty(rawUid))
                {
                    context.Fail(path + "：场景 UID 不能为空。");
                    return null;
                }
                if (!TryParseUid(rawUid, out long uid))
                {
                    context.Fail(path + "：场景 UID 不是合法的正整数：" + rawUid);
                    return null;
                }
                if (!TryReadObject(context, property.Value, path, out JsonElement element))
                    return null;

                string id = RequireString(context, element, "id", path);
                string entryLineUidRaw = RequireString(context, element, "entry_line", path);
                if (context.HasError)
                    return null;
                if (!TryParseUid(entryLineUidRaw, out long entryLineUid))
                {
                    context.Fail(path + "：entry_line 不是合法的 UID：" + entryLineUidRaw);
                    return null;
                }
                if (string.IsNullOrEmpty(id))
                {
                    context.Fail(path + "：场景业务 ID 不能为空。");
                    return null;
                }
                if (!sceneUids.Add(uid))
                {
                    context.Fail(path + "：场景 UID 重复。");
                    return null;
                }
                if (!sceneIds.Add(id))
                {
                    context.Fail(path + "：场景业务 ID 重复：" + id);
                    return null;
                }
                if (!indexByUid.TryGetValue(entryLineUid, out int entryLineIndex))
                {
                    context.Fail(path + "：entry_line 不存在：" + entryLineUidRaw);
                    return null;
                }

                SceneInfo scene = new SceneInfo();
                scene.Uid = uid;
                scene.Id = id;
                scene.EntryLineUid = entryLineUid;
                scene.EntryLineId = lines[entryLineIndex].Id;
                scenes.Add(scene);
            }

            scenes.Sort(delegate(SceneInfo left, SceneInfo right)
            {
                int result = string.CompareOrdinal(left.Id, right.Id);
                return result != 0 ? result : left.Uid.CompareTo(right.Uid);
            });

            if (!TryGetObjectProperty(context, root, "line_links", source, out JsonElement linksElement))
                return null;

            List<LinkRecord>[] outgoing = new List<LinkRecord>[lines.Count];
            for (int i = 0; i < outgoing.Length; i++)
                outgoing[i] = new List<LinkRecord>();
            HashSet<long> edgeUids = new HashSet<long>();

            foreach (JsonProperty property in linksElement.EnumerateObject())
            {
                string fromUidRaw = property.Name;
                string path = source + ".line_links." + fromUidRaw;
                if (!TryParseUid(fromUidRaw, out long fromUid))
                {
                    context.Fail(path + "：起点台词 UID 不是合法的正整数：" + fromUidRaw);
                    return null;
                }
                if (!indexByUid.TryGetValue(fromUid, out int fromIndex))
                {
                    context.Fail(path + "：起点台词不存在：" + fromUidRaw);
                    return null;
                }
                if (property.Value.ValueKind != JsonValueKind.Array)
                {
                    context.Fail(path + "：值必须是出边数组。");
                    return null;
                }

                foreach (JsonElement edgeElement in property.Value.EnumerateArray())
                {
                    if (edgeElement.ValueKind != JsonValueKind.Object)
                    {
                        context.Fail(path + "：出边必须是对象。");
                        return null;
                    }

                    string edgeUidRaw = RequireString(context, edgeElement, "uid", path);
                    string toLineUidRaw = RequireString(context, edgeElement, "to_line", path);
                    if (context.HasError)
                        return null;
                    if (string.IsNullOrEmpty(edgeUidRaw))
                    {
                        context.Fail(path + "：连线 UID 不能为空。");
                        return null;
                    }
                    if (!TryParseUid(edgeUidRaw, out long edgeUid))
                    {
                        context.Fail(path + "：连线 UID 不是合法的正整数：" + edgeUidRaw);
                        return null;
                    }
                    if (!edgeUids.Add(edgeUid))
                    {
                        context.Fail(path + "：连线 UID 重复：" + edgeUidRaw);
                        return null;
                    }
                    if (!TryParseUid(toLineUidRaw, out long toLineUid))
                    {
                        context.Fail(path + "：to_line 不是合法的 UID：" + toLineUidRaw);
                        return null;
                    }
                    if (!indexByUid.TryGetValue(toLineUid, out int toIndex))
                    {
                        context.Fail(path + "：目标台词不存在：" + toLineUidRaw);
                        return null;
                    }

                    outgoing[fromIndex].Add(new LinkRecord(edgeUid, toIndex));
                }
            }

            if (!ValidateFlow(context, lines, outgoing, source))
                return null;

            int[] rowPtr = new int[lines.Count + 1];
            for (int i = 0; i < lines.Count; i++)
                rowPtr[i + 1] = rowPtr[i] + outgoing[i].Count;

            int edgeCount = rowPtr[lines.Count];
            int[] colIdx = new int[edgeCount];
            long[] edgeUidArray = new long[edgeCount];
            int cursor = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                List<LinkRecord> edges = outgoing[i];
                for (int j = 0; j < edges.Count; j++)
                {
                    colIdx[cursor] = edges[j].ToIndex;
                    edgeUidArray[cursor] = edges[j].Uid;
                    cursor++;
                }
            }

            return new DialogueGraph(
                chapter,
                lines.ToArray(),
                scenes.ToArray(),
                rowPtr,
                colIdx,
                edgeUidArray);
        }

        private static bool ValidateFlow(
            LoadContext context,
            List<LineInfo> lines,
            List<LinkRecord>[] outgoing,
            string source)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                LineInfo line = lines[i];
                List<LinkRecord> edges = outgoing[i];
                string path = source + ".lines." + line.Uid + "(" + line.Id + ")";

                for (int j = 0; j < edges.Count; j++)
                {
                    if (edges[j].ToIndex == i)
                    {
                        context.Fail(path + "：不允许台词自循环。");
                        return false;
                    }
                }

                switch (line.FlowType)
                {
                    case LineFlowType.Next:
                        if (edges.Count != 1)
                        {
                            context.Fail(
                                path + "：flow_type=next 必须恰好有 1 条出边，实际 " + edges.Count + " 条。");
                            return false;
                        }
                        if (lines[edges[0].ToIndex].DisplayType == LineDisplayType.Option)
                        {
                            context.Fail(path + "：flow_type=next 的目标不能是 option 台词。");
                            return false;
                        }
                        break;

                    case LineFlowType.Choice:
                    case LineFlowType.Random:
                        if (edges.Count < 1)
                        {
                            context.Fail(path + "：flow_type=choice/random 至少需要 1 条出边。");
                            return false;
                        }
                        for (int j = 0; j < edges.Count; j++)
                        {
                            if (lines[edges[j].ToIndex].DisplayType != LineDisplayType.Option)
                            {
                                context.Fail(path + "：flow_type=choice/random 的目标必须是 option 台词。");
                                return false;
                            }
                        }
                        break;

                    case LineFlowType.End:
                        if (edges.Count != 0)
                        {
                            context.Fail(path + "：flow_type=end 不能有出边。");
                            return false;
                        }
                        break;

                    default:
                        context.Fail(path + "：不支持的 flow_type。");
                        return false;
                }
            }

            return true;
        }

        private static ChapterInfo FindChapter(
            LoadContext context,
            DialogueGlobal global,
            string chapterKey)
        {
            if (global.ChaptersByUid == null)
            {
                context.Fail("全局章节数据为空。");
                return null;
            }

            if (TryParseUid(chapterKey, out long chapterUid) &&
                global.ChaptersByUid.TryGetValue(chapterUid, out ChapterInfo chapter))
                return chapter;

            foreach (KeyValuePair<long, ChapterInfo> pair in global.ChaptersByUid)
            {
                if (pair.Value != null &&
                    string.Equals(pair.Value.Id, chapterKey, StringComparison.Ordinal))
                {
                    return pair.Value;
                }
            }

            context.Fail("找不到章节：" + chapterKey);
            return null;
        }

        private static bool EnsureCollectionEmpty(
            LoadContext context,
            JsonElement root,
            string name,
            string source)
        {
            JsonElement value;
            if (!root.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
                return true;
            if (value.ValueKind != JsonValueKind.Object)
            {
                context.Fail(source + "." + name + " 必须是对象。");
                return false;
            }

            foreach (JsonProperty property in value.EnumerateObject())
            {
                context.Fail(
                    source + "." + name + "." + property.Name +
                    "：当前 JSON 运行时尚未支持变量、条件或效果。");
                return false;
            }

            return true;
        }

        private static string ReadLocalizedText(
            LoadContext context,
            JsonElement parentObject,
            string propertyName,
            string path,
            Locale preferredLocale,
            Locale fallbackLocale,
            Locale defaultLocale)
        {
            string fieldPath = path + "." + propertyName;
            JsonElement map;
            if (!parentObject.TryGetProperty(propertyName, out map) ||
                map.ValueKind != JsonValueKind.Object)
            {
                context.Fail(fieldPath + " 必须是 {locale: text} 对象。");
                return null;
            }

            foreach (JsonProperty candidate in map.EnumerateObject())
            {
                if (candidate.Value.ValueKind != JsonValueKind.String)
                {
                    context.Fail(fieldPath + "." + candidate.Name + " 必须是字符串。");
                    return null;
                }
            }

            string value = GetTextForLocale(map, preferredLocale);
            if (!string.IsNullOrEmpty(value))
                return value;

            value = GetTextForLocale(map, fallbackLocale);
            if (!string.IsNullOrEmpty(value))
                return value;

            value = GetTextForLocale(map, defaultLocale);
            if (!string.IsNullOrEmpty(value))
                return value;

            foreach (JsonProperty candidate in map.EnumerateObject())
            {
                value = candidate.Value.GetString();
                if (!string.IsNullOrEmpty(value))
                    return value;
            }

            return string.Empty;
        }

        private static string GetTextForLocale(JsonElement map, Locale locale)
        {
            string localeId = locale.ToStorageValue();
            if (string.IsNullOrEmpty(localeId))
                return null;

            JsonElement value;
            if (!map.TryGetProperty(localeId, out value))
                return null;

            string text = value.GetString();
            return string.IsNullOrEmpty(text) ? null : text;
        }

        private static bool TryGetObjectProperty(
            LoadContext context,
            JsonElement parent,
            string propertyName,
            string path,
            out JsonElement value)
        {
            value = default;
            if (parent.ValueKind != JsonValueKind.Object)
            {
                context.Fail(path + " 必须是对象。");
                return false;
            }
            if (!parent.TryGetProperty(propertyName, out value))
            {
                context.Fail(path + " 缺少字段 " + propertyName + "。");
                return false;
            }
            if (value.ValueKind != JsonValueKind.Object)
            {
                context.Fail(path + "." + propertyName + " 必须是对象。");
                return false;
            }

            return true;
        }

        private static bool TryReadObject(
            LoadContext context,
            JsonElement value,
            string path,
            out JsonElement element)
        {
            if (value.ValueKind != JsonValueKind.Object)
            {
                context.Fail(path + " 必须是对象。");
                element = default;
                return false;
            }

            element = value;
            return true;
        }

        private static string RequireString(
            LoadContext context,
            JsonElement parent,
            string propertyName,
            string path)
        {
            JsonElement value;
            if (!parent.TryGetProperty(propertyName, out value) ||
                value.ValueKind != JsonValueKind.String)
            {
                context.Fail(path + "." + propertyName + " 必须是字符串。");
                return null;
            }

            return value.GetString();
        }

        private static string ReadOptionalString(
            LoadContext context,
            JsonElement parent,
            string propertyName,
            string path)
        {
            JsonElement value;
            if (!parent.TryGetProperty(propertyName, out value) ||
                value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
            if (value.ValueKind != JsonValueKind.String)
            {
                context.Fail(path + "." + propertyName + " 必须是字符串或 null。");
                return null;
            }

            return value.GetString();
        }

        private static bool RequireBool(
            LoadContext context,
            JsonElement parent,
            string propertyName,
            string path)
        {
            JsonElement value;
            if (!parent.TryGetProperty(propertyName, out value) ||
                (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False))
            {
                context.Fail(path + "." + propertyName + " 必须是布尔值。");
                return false;
            }

            return value.GetBoolean();
        }

        private static bool TryParseLineDisplayType(string raw, out LineDisplayType type)
        {
            switch (raw)
            {
                case "common": type = LineDisplayType.Common; return true;
                case "option": type = LineDisplayType.Option; return true;
                case "stage": type = LineDisplayType.Stage; return true;
                case "event": type = LineDisplayType.Event; return true;
                default: type = default; return false;
            }
        }

        private static bool TryParseLineFlowType(string raw, out LineFlowType type)
        {
            switch (raw)
            {
                case "next": type = LineFlowType.Next; return true;
                case "choice": type = LineFlowType.Choice; return true;
                case "random": type = LineFlowType.Random; return true;
                case "end": type = LineFlowType.End; return true;
                default: type = default; return false;
            }
        }

        private static bool TryParseCharacterType(string raw, out CharacterType type)
        {
            switch (raw)
            {
                case "player": type = CharacterType.Player; return true;
                case "main": type = CharacterType.Main; return true;
                case "supporting": type = CharacterType.Supporting; return true;
                case "npc": type = CharacterType.Npc; return true;
                case "extra": type = CharacterType.Extra; return true;
                case "narrator": type = CharacterType.Narrator; return true;
                case "system": type = CharacterType.System; return true;
                default: type = default; return false;
            }
        }

        private static bool TryParseUid(string raw, out long uid)
        {
            if (string.IsNullOrEmpty(raw))
            {
                uid = 0;
                return false;
            }

            return long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out uid) &&
                   uid > 0;
        }

        private sealed class LoadContext
        {
            public string Error { get; private set; }
            public bool HasError => !string.IsNullOrEmpty(Error);

            public bool Fail(string message)
            {
                if (!HasError)
                    Error = message;
                return false;
            }
        }

        private readonly struct LinkRecord
        {
            public readonly long Uid;
            public readonly int ToIndex;

            public LinkRecord(long uid, int toIndex)
            {
                Uid = uid;
                ToIndex = toIndex;
            }
        }
    }
}
