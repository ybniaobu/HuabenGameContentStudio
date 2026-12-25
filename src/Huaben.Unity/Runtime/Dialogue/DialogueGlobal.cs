using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 全局对话数据，包含项目信息以及所有角色和章节信息。
    /// </summary>
    internal sealed class DialogueGlobal
    {
        public Project Project { get; set; }
        
        public Dictionary<string, Chapter> Chapters { get; set; }
        
        public Dictionary<string, Character> Characters { get; set; }
        
        public Character GetCharacter(string id) => Characters[id];
        
        public Chapter GetChapter(string id) => Chapters[id];
    }
}
