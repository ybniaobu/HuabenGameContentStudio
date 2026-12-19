using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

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

    /// <summary>
    /// 写入 narrative.json 以及每个章节的 JSON 文件。
    /// </summary>
    /// <param name="session">当前项目会话。</param>
    /// <param name="outputDirectory">输出目录。</param>
    public static void Write(ProjectSessionService session, string outputDirectory)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("输出目录不能为空。", nameof(outputDirectory));
        }

        if (!session.IsProjectOpened)
        {
            throw new InvalidOperationException("没有打开项目。");
        }

        if (session.ProjectData.Count == 0)
        {
            throw new InvalidOperationException("项目数据为空。");
        }

        ProjectInfo project = session.ProjectData[0];

        if (project.OutputFormat != OutputFormat.Json)
        {
            throw new InvalidOperationException("当前项目输出格式不是 JSON。");
        }

        string defaultLocale = project.DefaultLocale.ToStorageValue();

        NarrativeJsonModel narrative = BuildNarrative(session, project, defaultLocale);
        List<(string FileName, ChapterJsonModel Model)> chapterFiles =
            BuildChapterFiles(session, defaultLocale);

        Directory.CreateDirectory(outputDirectory);

        WriteJson(
            Path.Combine(outputDirectory, "narrative.json"),
            narrative);

        foreach ((string fileName, ChapterJsonModel model) in chapterFiles)
        {
            WriteJson(
                Path.Combine(outputDirectory, fileName),
                model);
        }
    }

    private static NarrativeJsonModel BuildNarrative(
        ProjectSessionService session,
        ProjectInfo project,
        string defaultLocale)
    {
        Dictionary<string, NarrativeChapterJsonModel> chapters = new();
        foreach (ChapterInfo chapter in session.ChapterData.Items)
        {
            chapters[Uid(chapter.Uid)] = new NarrativeChapterJsonModel
            {
                Id = chapter.Id,
                Title = Localize(chapter.Title, defaultLocale)
            };
        }

        Dictionary<string, NarrativeCharacterJsonModel> characters = new();
        foreach (CharacterInfo character in session.CharacterData.Items)
        {
            characters[Uid(character.Uid)] = new NarrativeCharacterJsonModel
            {
                Id = character.Id,
                Name = Localize(character.Name, defaultLocale),
                Portrait = NullIfWhiteSpace(character.Portrait),
                Color = NullIfWhiteSpace(character.Color)
            };
        }

        return new NarrativeJsonModel
        {
            Project = new NarrativeProjectJsonModel
            {
                Name = project.Name,
                Version = project.Version,
                DefaultLocale = defaultLocale,
                Locale =
                [
                    new LocaleJsonModel
                    {
                        Id = defaultLocale,
                        DisplayName = project.DefaultLocale.ToDisplayName()
                    }
                ],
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

    private static List<(string FileName, ChapterJsonModel Model)> BuildChapterFiles(
        ProjectSessionService session,
        string defaultLocale)
    {
        List<(string FileName, ChapterJsonModel Model)> files = new();
        HashSet<string> fileNames = new(StringComparer.OrdinalIgnoreCase);

        foreach (ChapterInfo chapter in session.ChapterData.Items)
        {
            if (string.IsNullOrWhiteSpace(chapter.Id))
            {
                throw new InvalidOperationException(
                    $"章节 UID {Uid(chapter.Uid)} 的业务 ID 为空，无法生成 JSON 文件。");
            }

            if (!fileNames.Add(chapter.Id))
            {
                throw new InvalidOperationException(
                    $"章节业务 ID 重复：{chapter.Id}");
            }

            files.Add((
                $"{chapter.Id}.json",
                BuildChapter(session, chapter, defaultLocale)));
        }

        return files;
    }

    private static ChapterJsonModel BuildChapter(
        ProjectSessionService session,
        ChapterInfo chapter,
        string defaultLocale)
    {
        List<LineInfo> lines = session.LineData.Items
            .Where(line =>
                line.ChapterUid == chapter.Uid &&
                line.DisplayType != LineDisplayType.Comment &&
                line.FlowType != LineFlowType.Comment)
            .ToList();

        HashSet<long> bakedLineUids = lines
            .Select(line => line.Uid)
            .ToHashSet();

        Dictionary<string, ChapterSceneJsonModel> scenes = new();
        foreach (SceneInfo scene in session.SceneData.Items)
        {
            if (scene.ChapterUid != chapter.Uid)
            {
                continue;
            }

            scenes[Uid(scene.Uid)] = new ChapterSceneJsonModel
            {
                Id = scene.Id,
                EntryLine = scene.EntryLineUid is long entryLineUid
                    ? Uid(entryLineUid)
                    : string.Empty
            };
        }

        Dictionary<string, ChapterLineJsonModel> lineModels = new();
        foreach (LineInfo line in lines)
        {
            lineModels[Uid(line.Uid)] = new ChapterLineJsonModel
            {
                Id = line.Id,
                DisplayType = line.DisplayType.ToStorageValue(),
                FlowType = line.FlowType.ToStorageValue(),
                CharacterUid = line.CharacterUid is long characterUid
                    ? Uid(characterUid)
                    : null,
                Once = line.Once,
                VisibleIf = NullIfWhiteSpace(line.VisibleIf),
                EnabledIf = NullIfWhiteSpace(line.EnabledIf),
                Texts = Localize(line.DefaultText, defaultLocale)
            };
        }

        Dictionary<string, List<ChapterLineLinkJsonModel>> lineLinks = new();
        foreach (LineLinkInfo link in session.LineLinkData.Items
            .Where(link =>
                link.ChapterUid == chapter.Uid &&
                link.FromLineUid is long fromLineUid &&
                bakedLineUids.Contains(fromLineUid) &&
                link.ToLineUid is long toLineUid &&
                bakedLineUids.Contains(toLineUid))
            .OrderBy(link => link.FromLineUid)
            .ThenBy(link => link.Seq))
        {
            long fromLineUid = link.FromLineUid!.Value;
            string fromKey = Uid(fromLineUid);

            if (!lineLinks.TryGetValue(
                fromKey,
                out List<ChapterLineLinkJsonModel>? outgoing))
            {
                outgoing = new List<ChapterLineLinkJsonModel>();
                lineLinks[fromKey] = outgoing;
            }

            outgoing.Add(new ChapterLineLinkJsonModel
            {
                Uid = Uid(link.Uid),
                ToLine = Uid(link.ToLineUid!.Value),
                Seq = link.Seq
            });
        }

        return new ChapterJsonModel
        {
            ChapterUid = Uid(chapter.Uid),
            ChapterId = chapter.Id,
            Scenes = scenes,
            Lines = lineModels,
            LineLinks = lineLinks
        };
    }

    private static Dictionary<string, string> Localize(
        string text,
        string locale)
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

    private static string Uid(long uid)
    {
        return uid.ToString(CultureInfo.InvariantCulture);
    }

    private static void WriteJson<T>(string path, T model)
    {
        string json = JsonSerializer.Serialize(model, JsonOptions);
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }
}
