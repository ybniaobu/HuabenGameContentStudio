using System.IO;
using System.Text.Json;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue.Json
{
    /// <summary>
    /// 读取编辑器烘焙的 JSON 产物。
    /// 数据合法性由烘焙阶段保证，这里只负责解析和构建运行时图。
    /// </summary>
    /// <remarks>
    /// 切换语言需要重启游戏并重新初始化本地化配置。
    /// TODO: 日后实现基于 Addressable 的资源加载，当前仅使用 System.IO 读取。
    /// TODO：补充异步加载接口。
    /// </remarks>
    internal static class DialogueJsonLoader
    {
        private const string GlobalFileName = "dialogue_global.json";
        
        /// <summary>
        /// 反序列化章节、角色、台词、场景等模型时共用的 JSON 选项。
        /// </summary>
        /// <remarks>
        /// 必须在首次用于 JsonSerializer 之前调用 InitializeLocalization 配置本地化 Converter
        /// </remarks>
        public static JsonSerializerOptions ItemOptions { get; } = new ()
        {
            TypeInfoResolver = DialogueJsonContext.Default,
            Converters =
            {
                new LocaleJsonConverter(),
                new CharacterTypeJsonConverter(),
                new LineDisplayTypeJsonConverter(),
                new LineFlowTypeJsonConverter()
            }
        };

        /// <summary>
        /// 为本地化文本反序列化配置当前语言和回退语言。
        /// </summary>
        /// <param name="locale">运行时使用的语言。</param>
        /// <param name="fallbackLocale">当前语言缺少文本时使用的回退语言。</param>
        /// <remarks>
        /// 必须在首次调用 <see cref="LoadGlobal"/> 或 <see cref="LoadChapter"/> 之前调用。
        /// 当前只支持在游戏加载阶段初始化一次。
        /// </remarks>
        public static void InitializeLocalization(Locale locale, Locale fallbackLocale)
        {
            ItemOptions.Converters.Add(new LocalizedTextJsonConverter(locale, fallbackLocale));
        }

        /// <summary>
        /// 同步加载全局对话数据 <c>dialogue_global.json</c> 并构建运行时全局对话数据模型。
        /// </summary>
        /// <param name="directoryPath">烘焙产物目录。</param>
        /// <exception cref="IOException">全局文件不存在、路径无效或读取失败。</exception>
        /// <exception cref="JsonException">JSON 格式无效或无法反序列化。</exception>
        /// <remarks>
        /// 调用前必须已通过 <see cref="InitializeLocalization"/> 配置本地化语言。
        /// </remarks>
        public static DialogueGlobal LoadGlobal(string directoryPath)
        {
            string path = Path.Combine(directoryPath, GlobalFileName);
            
            JsonSerializerOptions rootOptions = new(); // 全局 JSON 只在启动时加载一次，不缓存，交给 GC。
            rootOptions.Converters.Add(new DialogueGlobalJsonConverter());

            using FileStream stream = File.OpenRead(path);
            DialogueGlobal result = JsonSerializer.Deserialize<DialogueGlobal>(stream, rootOptions)!;
            return result;
        }
        
        /// <summary>
        /// 同步加载指定章节 dialogue_{chapter.Id}.json 并构建运行时对话图。
        /// </summary>
        /// <param name="directoryPath">烘焙产物目录。</param>
        /// <param name="global">由 <see cref="LoadGlobal"/> 返回的全局数据。</param>
        /// <param name="chapterKey">要加载的章节业务 ID。</param>
        /// <param name="runtimeMode">运行时邻接结构类型。</param>
        /// <exception cref="IOException">全局文件不存在、路径无效或读取失败。</exception>
        /// <exception cref="JsonException">JSON 格式无效或无法反序列化。</exception>
        /// <remarks>
        /// 调用前必须已通过 <see cref="InitializeLocalization"/> 配置本地化语言。
        /// </remarks>
        public static DialogueGraph LoadChapter(string directoryPath, DialogueGlobal global, string chapterKey, 
            DialogueRuntimeMode runtimeMode = DialogueRuntimeMode.Csr)
        {
            Chapter chapter = global.GetChapter(chapterKey);
            string path = Path.Combine(directoryPath, $"dialogue_{chapter.Id}.json");
            
            JsonSerializerOptions rootOptions = new(); // 每章新建，交给 GC
            if (runtimeMode == DialogueRuntimeMode.Csr)
                rootOptions.Converters.Add(new CsrDialogueGraphJsonConverter(chapter));
            else
                rootOptions.Converters.Add(new ListDialogueGraphJsonConverter(chapter));
            
            using FileStream stream = File.OpenRead(path);
            DialogueGraph graph = JsonSerializer.Deserialize<DialogueGraph>(stream, rootOptions)!;
            return graph;
        }
    }
}
