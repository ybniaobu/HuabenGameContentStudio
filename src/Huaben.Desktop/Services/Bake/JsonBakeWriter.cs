using System;
using System.Collections.Generic;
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
        List<ChapterInfo> chapters = chapterData.Items
            .OrderBy(chapter => chapter.Id, StringComparer.Ordinal)
            .ToList();
        
        List<ChaptersJsonModel> chapterModels = new(chapters.Count);
        foreach (ChapterInfo chapter in chapters)
        {
            chapterModels.Add(new ChaptersJsonModel
            {
                Id = chapter.Id,
                Title = Localize(defaultLocale, chapter.Title)
            });
        }

        // 构建角色字典
        List<CharacterInfo> characters = characterData.Items
            .OrderBy(character => character.Id, StringComparer.Ordinal)
            .ToList();
        
        List<CharactersJsonModel> characterModels = new(characters.Count);
        foreach (CharacterInfo character in characters)
        {
            characterModels.Add(new CharactersJsonModel
            {
                Id = character.Id,
                Name = Localize(defaultLocale, character.Name),
                Portrait = NullIfWhiteSpace(character.Portrait),
                Color = NullIfWhiteSpace(character.Color),
                Type = character.Type.ToStorageValue()
            });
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
            Chapters = chapterModels,
            Characters = characterModels,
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
        
        // 构建 scene json model 字典
        List<SceneInfo> scenes = sceneData.Items
            .Where(scene => 
                scene.ChapterUid == chapter.Uid && 
                !string.IsNullOrWhiteSpace(scene.EntryLineId))
            .OrderBy(scene => scene.Id, StringComparer.Ordinal)
            .ToList();
        
        List<SceneJsonModel> sceneModels = new(scenes.Count);
        foreach (SceneInfo scene in scenes)
        {
            sceneModels.Add(new SceneJsonModel
            {
                Id = scene.Id,
                EntryLine = scene.EntryLineId
            });
        }

        // 构建 line json model 字典
        List<LineInfo> lines = lineData.Items
            .Where(line => line.ChapterUid == chapter.Uid &&
                           line.DisplayType != LineDisplayType.Comment &&
                           line.FlowType != LineFlowType.Comment)
            .OrderBy(line => line.Id, StringComparer.Ordinal)
            .ToList();

        List<LineJsonModel> lineModels = new(lines.Count);
        foreach (LineInfo line in lines)
        {
            lineModels.Add(new LineJsonModel
            {
                Id = line.Id,
                CharacterId = NullIfWhiteSpace(line.CharacterId),
                DisplayType = line.DisplayType.ToStorageValue(),
                FlowType = line.FlowType.ToStorageValue(),
                Once = line.Once,
                VisibleIf = NullIfWhiteSpace(line.VisibleIf),
                EnabledIf = NullIfWhiteSpace(line.EnabledIf),
                Texts = Localize(defaultLocale, line.DefaultText)
            });
        }
        
        // 构建 line link json model 字典
        HashSet<string> bakedLineIds = lines.Select(line => line.Id).ToHashSet();
        List<LineLinkInfo> lineLinks = lineLinkData.Items
            .Where(lineLink =>
                lineLink.ChapterUid == chapter.Uid &&
                !string.IsNullOrWhiteSpace(lineLink.FromLineId) &&
                bakedLineIds.Contains(lineLink.FromLineId) &&
                !string.IsNullOrWhiteSpace(lineLink.ToLineId) &&
                bakedLineIds.Contains(lineLink.ToLineId))
            .OrderBy(link => link.FromLineId, StringComparer.Ordinal)
            .ThenBy(link => link.Seq)
            .ToList();
        
        List<LineLinkJsonModel> lineLinkModels = new();
        
        string? currentFrom = null;
        List<string>? currentToLines = null;
        
        foreach (LineLinkInfo link in lineLinks)
        {
            if (!string.Equals(currentFrom, link.FromLineId, StringComparison.Ordinal))
            {
                currentFrom = link.FromLineId;
                currentToLines = new List<string>();

                lineLinkModels.Add(new LineLinkJsonModel
                {
                    FromLine = currentFrom,
                    ToLines = currentToLines
                });
            }

            currentToLines!.Add(link.ToLineId);
        }

        return new ChapterJsonModel
        {
            ChapterId = chapter.Id,
            Scenes = sceneModels,
            Lines = lineModels,
            LineLinks = lineLinkModels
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

    private static void WriteJson<T>(string path, T model)
    {
        string json = JsonSerializer.Serialize(model, JsonOptions);
        File.WriteAllText(path, json, Utf8NoBom);
    }
}
