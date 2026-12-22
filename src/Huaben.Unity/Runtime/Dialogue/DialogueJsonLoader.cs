using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using UnityEngine;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 读取编辑器烘焙的 JSON 产物。
    /// 数据合法性由烘焙阶段保证，这里只负责解析和构建运行时图。
    /// </summary>
    /// <remarks>
    /// TODO：补充异步加载接口
    /// </remarks>
    internal static class DialogueJsonLoader
    {
        private const string GlobalFileName = "dialogue_global.json";

        public static bool TryLoadGlobal(string directoryPath, Locale locale, out DialogueGlobal? global)
        {
            try
            {
                string globalPath = Path.Combine(directoryPath, GlobalFileName);
                string json = File.ReadAllText(globalPath, Encoding.UTF8);
                using JsonDocument document = JsonDocument.Parse(json);
                global = ReadGlobal(document.RootElement, locale);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"{GlobalFileName} 加载失败：{exception.Message}");
                global = null;
                return false;
            }
        }

        private static DialogueGlobal ReadGlobal(JsonElement root, Locale? locale)
        {
            Project project = ReadProject(root);
            Locale selectedLocale = locale ?? project.FallbackLocale;

            Dictionary<string, Character> characters =
                ReadCharacters(root, selectedLocale, project);
            Dictionary<string, Chapter> chapters =
                ReadChapters(root, selectedLocale, project);

            return new DialogueGlobal(project, characters, chapters);
        }

        private static Project ReadProject(JsonElement root)
        {
            JsonElement element = root.GetProperty("project");
            Project project = new Project();

            project.Name = GetString(element, "name");
            project.Author = GetString(element, "author");
            project.Version = GetString(element, "version");

            LocaleExtensions.TryParse(GetString(element, "default_locale"), out Locale defaultLocale);
            LocaleExtensions.TryParse(GetString(element, "fallback_locale"), out Locale fallbackLocale);

            project.DefaultLocale = defaultLocale;
            project.FallbackLocale = fallbackLocale;
            project.OutputFormat = GetString(element, "output_format");
            project.RuntimeLayout = GetString(element, "runtime_layout");
            project.BinaryLayout = GetString(element, "binary_layout");

            return project;
        }

        private static Dictionary<string, Character> ReadCharacters(
            JsonElement root,
            Locale locale,
            Project project)
        {
            JsonElement charactersElement = root.GetProperty("characters");
            Dictionary<string, Character> characters =
                new Dictionary<string, Character>(StringComparer.Ordinal);

            foreach (JsonProperty property in charactersElement.EnumerateObject())
            {
                string id = property.Name;
                JsonElement element = property.Value;

                Character character = new Character();
                character.Id = id;
                character.Name = ReadLocalizedText(
                    element, "name", locale, project.FallbackLocale, project.DefaultLocale);
                character.Portrait = GetOptionalString(element, "portrait")!;
                character.Color = GetOptionalString(element, "color")!;
                character.Type = ParseCharacterType(GetString(element, "type"));

                characters.Add(id, character);
            }

            return characters;
        }

        private static Dictionary<string, Chapter> ReadChapters(
            JsonElement root,
            Locale locale,
            Project project)
        {
            JsonElement chaptersElement = root.GetProperty("chapters");
            Dictionary<string, Chapter> chapters =
                new Dictionary<string, Chapter>(StringComparer.Ordinal);

            foreach (JsonProperty property in chaptersElement.EnumerateObject())
            {
                string id = property.Name;
                JsonElement element = property.Value;

                Chapter chapter = new Chapter();
                chapter.Id = id;
                chapter.Title = ReadLocalizedText(
                    element, "title", locale, project.FallbackLocale, project.DefaultLocale);

                chapters.Add(id, chapter);
            }

            return chapters;
        }

        /// <summary>
        /// 加载一章的 dialogue_{chapterId}.json。
        /// chapterKey 是章节业务 ID（如 ch01）。
        /// </summary>
        public static bool TryLoadChapter(
            string directoryPath,
            DialogueGlobal global,
            string chapterKey,
            Locale locale,
            Locale fallbackLocale,
            out DialogueGraph? graph)
        {
            try
            {
                Chapter chapter = global.GetChapter(chapterKey);
                string fileName = $"dialogue_{chapter.Id}.json";
                string chapterPath = Path.Combine(directoryPath, fileName);
                string json = File.ReadAllText(chapterPath, Encoding.UTF8);

                using JsonDocument document = JsonDocument.Parse(json);
                graph = ReadGraph(document.RootElement, chapter, global.Project, locale, fallbackLocale);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"章节 {chapterKey} 加载失败：{exception.Message}");
                graph = null;
                return false;
            }
        }

        private static DialogueGraph ReadGraph(
            JsonElement root,
            Chapter chapter,
            Project project,
            Locale locale,
            Locale fallbackLocale)
        {
            Locale defaultLocale = project.DefaultLocale;

            JsonElement linesElement = root.GetProperty("lines");
            List<Line> lines = new List<Line>();

            foreach (JsonProperty property in linesElement.EnumerateObject())
            {
                string id = property.Name;
                JsonElement element = property.Value;

                Line line = new Line();
                line.Id = id;
                line.CharacterId = GetOptionalString(element, "character_id")!;
                line.DisplayType = ParseLineDisplayType(GetString(element, "display_type"));
                line.FlowType = ParseLineFlowType(GetString(element, "flow_type"));
                line.Once = element.GetProperty("once").GetBoolean();
                line.VisibleIf = GetOptionalString(element, "visible_if")!;
                line.EnabledIf = GetOptionalString(element, "enabled_if")!;
                line.Text = ReadLocalizedText(
                    element, "texts", locale, fallbackLocale, defaultLocale);

                lines.Add(line);
            }

            lines.Sort(delegate(Line left, Line right)
            {
                return string.CompareOrdinal(left.Id, right.Id);
            });

            Dictionary<string, int> indexById =
                new Dictionary<string, int>(lines.Count, StringComparer.Ordinal);
            for (int i = 0; i < lines.Count; i++)
                indexById.Add(lines[i].Id, i);

            JsonElement scenesElement = root.GetProperty("scenes");
            List<Scene> scenes = new List<Scene>();

            foreach (JsonProperty property in scenesElement.EnumerateObject())
            {
                string id = property.Name;
                JsonElement element = property.Value;

                string entryLineId = GetString(element, "entry_line");
                Scene scene = new Scene();
                scene.Id = id;
                scene.EntryLineId = lines[indexById[entryLineId]].Id;
                scenes.Add(scene);
            }

            scenes.Sort(delegate(Scene left, Scene right)
            {
                return string.CompareOrdinal(left.Id, right.Id);
            });

            JsonElement linksElement = root.GetProperty("line_links");
            List<int>[] outgoing = new List<int>[lines.Count];
            for (int i = 0; i < outgoing.Length; i++)
                outgoing[i] = new List<int>();

            foreach (JsonProperty property in linksElement.EnumerateObject())
            {
                int fromIndex = indexById[property.Name];

                foreach (JsonElement edgeElement in property.Value.EnumerateArray())
                {
                    string toLineId = GetString(edgeElement, "to_line");
                    outgoing[fromIndex].Add(indexById[toLineId]);
                }
            }

            return new DialogueGraph(
                chapter,
                lines.ToArray(),
                scenes.ToArray(),
                CsrLineAdjacency.Build(outgoing));
        }

        private static string ReadLocalizedText(
            JsonElement parentObject,
            string propertyName,
            Locale preferredLocale,
            Locale fallbackLocale,
            Locale defaultLocale)
        {
            JsonElement map = parentObject.GetProperty(propertyName);
            string? value = GetTextForLocale(map, preferredLocale);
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

        private static string? GetTextForLocale(JsonElement map, Locale locale)
        {
            string localeId = locale.ToStorageValue();
            if (string.IsNullOrEmpty(localeId))
                return null;

            string? text = map.TryGetProperty(localeId, out JsonElement value)
                ? value.GetString()
                : null;
            return string.IsNullOrEmpty(text) ? null : text;
        }

        private static string GetString(JsonElement parent, string propertyName)
        {
            return parent.GetProperty(propertyName).GetString()!;
        }

        private static string? GetOptionalString(JsonElement parent, string propertyName)
        {
            if (!parent.TryGetProperty(propertyName, out JsonElement value) ||
                value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return value.GetString();
        }

        private static LineDisplayType ParseLineDisplayType(string raw)
        {
            switch (raw)
            {
                case "common": return LineDisplayType.Common;
                case "option": return LineDisplayType.Option;
                case "stage": return LineDisplayType.Stage;
                case "event": return LineDisplayType.Event;
                default: return default;
            }
        }

        private static LineFlowType ParseLineFlowType(string raw)
        {
            switch (raw)
            {
                case "next": return LineFlowType.Next;
                case "choice": return LineFlowType.Choice;
                case "random": return LineFlowType.Random;
                case "end": return LineFlowType.End;
                default: return default;
            }
        }

        private static CharacterType ParseCharacterType(string raw)
        {
            switch (raw)
            {
                case "player": return CharacterType.Player;
                case "main": return CharacterType.Main;
                case "supporting": return CharacterType.Supporting;
                case "npc": return CharacterType.Npc;
                case "extra": return CharacterType.Extra;
                case "narrator": return CharacterType.Narrator;
                case "system": return CharacterType.System;
                default: return default;
            }
        }
    }
}
