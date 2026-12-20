using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Huaben.Desktop.Models;

namespace Huaben.Desktop.Services;

/// <summary>
/// 将当前项目数据烘焙为运行时 JSON 产物。
/// </summary>
public static class JsonBakeWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    /// <summary>
    /// 写入 dialogue_global.json 以及每个章节的 dialogue_{chapter_id}.json 文件。
    /// </summary>
    /// <param name="session">当前项目会话。</param>
    /// <param name="outputDirectory">输出目录。</param>
    public static void Write(ProjectSessionService session, string outputDirectory)
    {
        GlobalJsonModel globalFile = BuildGlobalFile(session);
        List<ChapterJsonModel> chapterFiles = BuildChapterFiles(session);
        
        WriteJson(Path.Combine(outputDirectory, "dialogue_global.json"), globalFile);

        foreach (ChapterJsonModel model in chapterFiles)
        {
            string fileName = $"dialogue_{model.ChapterId}.json";
            string filePath = Path.Combine(outputDirectory, fileName);
            WriteJson(filePath, model);
        }
    }

    /// <summary>
    /// 构建 dialogue_global.json 文件模型。
    /// </summary>
    private static GlobalJsonModel BuildGlobalFile(ProjectSessionService session)
    {
        ProjectInfo project = session.ProjectData[0];
        KeyedTableData<ChapterInfo> chapterData = session.ChapterData;
        KeyedTableData<CharacterInfo> characterData = session.CharacterData;
        
        string defaultLocale = project.DefaultLocale.ToStorageValue();
        
        // 构建章节字典
        Dictionary<string, ChaptersJsonModel> chapters = new();
        for (int i = 0; i < chapterData.Count; i++)
        {
            ChapterInfo chapter = chapterData[i];
            chapters[JsonUid(chapter.Uid)] = new ChaptersJsonModel
            {
                Id = chapter.Id,
                Title = Localize(defaultLocale, chapter.Title)
            };
        }

        // 构建角色字典
        Dictionary<string, CharactersJsonModel> characters = new();
        for (int i = 0; i < characterData.Count; i++)
        {
            CharacterInfo character = characterData[i];
            characters[JsonUid(character.Uid)] = new CharactersJsonModel
            {
                Id = character.Id,
                Name = Localize(defaultLocale, character.Name),
                Portrait = NullIfWhiteSpace(character.Portrait),
                Color = NullIfWhiteSpace(character.Color),
                Type = character.Type.ToStorageValue()
            };
        }

        return new GlobalJsonModel
        {
            Project = new ProjectJsonModel
            {
                Name = project.Name,
                Author = project.Author,
                Version = project.Version,
                DefaultLocale = defaultLocale,
                FallbackLocale = project.FallbackLocale.ToStorageValue(),
                OutputFormat = OutputFormat.Json.ToStorageValue(),
                RuntimeLayout = project.RuntimeLayout.ToStorageValue(),
                BinaryLayout = project.BinaryLayout.ToStorageValue()
            },
            Chapters = chapters,
            Characters = characters,
            Variables = new Dictionary<string, object>(),
            Conditions = new Dictionary<string, object>(),
            Effects = new Dictionary<string, object>()
        };
    }

    /// <summary>
    /// 构建所有章节的 dialogue_{chapter_id}.json 文件模型。
    /// </summary>
    private static List<ChapterJsonModel> BuildChapterFiles(ProjectSessionService session)
    {
        KeyedTableData<ChapterInfo> chapterData = session.ChapterData;
        string defaultLocale = session.ProjectData[0].DefaultLocale.ToStorageValue();
        
        List<ChapterJsonModel> files = new();
        
        for (int i = 0; i < chapterData.Count; i++)
        {
            ChapterInfo chapter = chapterData[i];
            files.Add(BuildChapter(session, chapter, defaultLocale));
        }

        return files;
    }

    /// <summary>
    /// 构建一个章节的 dialogue_{chapter_id}.json 文件模型。
    /// </summary>
    private static ChapterJsonModel BuildChapter(ProjectSessionService session, 
        ChapterInfo chapter, string defaultLocale)
    {
        KeyedTableData<SceneInfo> sceneData = session.SceneData;
        KeyedTableData<LineInfo> lineData = session.LineData;
        UidTableData<LineLinkInfo> lineLinkData = session.LineLinkData;

        // 构建场景字典
        Dictionary<string, SceneJsonModel> scenes = new();
        for (int i = 0; i < sceneData.Count; i++)
        {
            SceneInfo scene = sceneData[i];
            if (scene.ChapterUid != chapter.Uid)  continue;
            if (scene.EntryLineUid is null) continue;

            scenes[JsonUid(scene.Uid)] = new SceneJsonModel
            {
                Id = scene.Id,
                EntryLine = JsonUid(scene.EntryLineUid.Value)
            };
        }
        
        // 构建台词字典
        List<LineInfo> lines = lineData.Items
            .Where(line =>
                line.ChapterUid == chapter.Uid &&
                line.DisplayType != LineDisplayType.Comment &&
                line.FlowType != LineFlowType.Comment)
            .ToList();

        HashSet<long> bakedLineUids = lines
            .Select(line => line.Uid)
            .ToHashSet();
        
        Dictionary<string, LineJsonModel> lineModels = new();
        foreach (LineInfo line in lines)
        {
            lineModels[JsonUid(line.Uid)] = new LineJsonModel
            {
                Id = line.Id,
                CharacterUid = line.CharacterUid is long characterUid
                    ? JsonUid(characterUid)
                    : null,
                DisplayType = line.DisplayType.ToStorageValue(),
                FlowType = line.FlowType.ToStorageValue(),
                Once = line.Once,
                VisibleIf = NullIfWhiteSpace(line.VisibleIf),
                EnabledIf = NullIfWhiteSpace(line.EnabledIf),
                Texts = Localize(defaultLocale, line.DefaultText)
            };
        }

        // 构建台词连线字典
        List<LineLinkInfo> links = lineLinkData.Items
            .Where(link =>
                link.ChapterUid == chapter.Uid &&
                link.FromLineUid != null &&
                bakedLineUids.Contains(link.FromLineUid.Value) &&
                link.ToLineUid != null &&
                bakedLineUids.Contains(link.ToLineUid.Value))
            .OrderBy(link => link.FromLineUid)
            .ThenBy(link => link.Seq)
            .ToList();
        
        Dictionary<string, List<LineLinkJsonModel>> lineLinks = new();
        foreach (LineLinkInfo link in links)
        {
            long fromLineUid = link.FromLineUid!.Value;
            string fromKey = JsonUid(fromLineUid);

            if (!lineLinks.TryGetValue(fromKey, out List<LineLinkJsonModel>? outgoing))
            {
                outgoing = new List<LineLinkJsonModel>();
                lineLinks[fromKey] = outgoing;
            }

            outgoing.Add(new LineLinkJsonModel
            {
                Uid = JsonUid(link.Uid),
                ToLine = JsonUid(link.ToLineUid!.Value)
            });
        }

        return new ChapterJsonModel
        {
            ChapterUid = JsonUid(chapter.Uid),
            ChapterId = chapter.Id,
            Scenes = scenes,
            Lines = lineModels,
            LineLinks = lineLinks
        };
    }

    private static Dictionary<string, string> Localize(string locale, string text) // TODO: 未来支持多语言
    {
        return new Dictionary<string, string>
        {
            [locale] = text
        };
    }

    private static string? NullIfWhiteSpace(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string JsonUid(long uid)
    {
        return uid.ToString(CultureInfo.InvariantCulture);
    }

    private static void WriteJson<T>(string path, T model)
    {
        string json = JsonSerializer.Serialize(model, JsonOptions);
        File.WriteAllText(path, json, Utf8NoBom);
    }
}
