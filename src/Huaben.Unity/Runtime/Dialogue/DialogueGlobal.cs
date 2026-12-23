using System.Collections.Generic;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 全局对话数据，包含项目信息以及所有角色和章节信息。
    /// </summary>
    internal sealed class DialogueGlobal
    {
        [JsonPropertyName("project")]
        public Project Project { get; set; }
        
        [JsonPropertyName("chapters")]
        public Dictionary<string, Chapter> Chapters { get; set; }
        
        [JsonPropertyName("characters")]
        public Dictionary<string, Character> Characters { get; set; }
        
        public Character GetCharacter(string id) => Characters[id];
        public Chapter GetChapter(string id) => Chapters[id];
    }
}
