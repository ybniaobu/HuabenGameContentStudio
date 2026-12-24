using System.Collections.Generic;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue.Json
{
    /// <summary>
    /// 对话 JSON 模型的 System.Text.Json 源生成上下文。
    /// </summary>
    /// <remarks>
    /// 为 <see cref="DialogueJsonLoader.ItemOptions"/> 提供 JSON 类型元数据，
    /// 覆盖项目、角色、章节、台词和场景模型，以及作为根类型反序列化的章节字典和角色字典。
    /// <para>
    /// 本地化文本、Locale 和枚举的运行时 Converter 由
    /// <see cref="DialogueJsonLoader.ItemOptions"/> 注册。
    /// 全局数据和章节图的根类型由自定义 Converter 处理，不包含在此上下文中。
    /// </para>
    /// </remarks>
    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(Project))]
    [JsonSerializable(typeof(Character))]
    [JsonSerializable(typeof(Chapter))]
    [JsonSerializable(typeof(Line))]
    [JsonSerializable(typeof(Scene))]
    internal partial class DialogueJsonContext : JsonSerializerContext
    {
        
    }
}