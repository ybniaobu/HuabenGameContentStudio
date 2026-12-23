using System;
using System.Collections.Generic;
using System.IO;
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

        private static JsonSerializerOptions CreateOptions(Locale locale, Locale fallbackLocale)
        {
            JsonSerializerOptions options = new()
            {
                TypeInfoResolver = DialogueJsonContext.Default
            };

            options.Converters.Add(new LocalizedTextJsonConverter(locale, fallbackLocale));
            return options;
        }

        public static DialogueGlobal LoadGlobal(string directoryPath, Locale locale, Locale fallbackLocale)
        {
            string path = Path.Combine(directoryPath, GlobalFileName);
            JsonSerializerOptions options = CreateOptions(locale, fallbackLocale);

            using FileStream stream = File.OpenRead(path);
            DialogueGlobal result = JsonSerializer.Deserialize<DialogueGlobal>(stream, options)!;

            /*
            TODO: 这里的 Id 赋值逻辑可以考虑放到 DialogueGlobal 的构造函数里，或者在 DialogueGlobal 的反序列化回调里处理。
            TODO: 也可以考虑在烘焙阶段多写一个字段，或者使用自定义 DictionaryJsonConverter 处理
            */
            
            foreach (var pair in result.Chapters)
                pair.Value.Id = pair.Key;
            
            foreach (var pair in result.Characters)
                pair.Value.Id = pair.Key;

            return result;
        }
        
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
                string path = Path.Combine(
                    directoryPath, $"dialogue_{chapter.Id}.json");

                // Line / Scene 等模型：走源生成
                JsonSerializerOptions itemOptions = CreateOptions(locale, fallbackLocale);

                // DialogueGraph 根：只注册自定义 Converter，不要 TypeInfoResolver
                JsonSerializerOptions rootOptions = new();
                rootOptions.Converters.Add(
                    new DialogueGraphJsonConverter(chapter, itemOptions));

                using FileStream stream = File.OpenRead(path);
                graph = JsonSerializer.Deserialize<DialogueGraph>(stream, rootOptions)!;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"章节 {chapterKey} 加载失败：{exception.Message}");
                graph = null;
                return false;
            }
        }
    }
}
