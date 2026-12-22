using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 全局对话数据，包含项目信息以及所有角色和章节信息。
    /// </summary>
    internal sealed class DialogueGlobal
    {
        private readonly Dictionary<string, Character> _charactersById;
        private readonly Dictionary<string, Chapter> _chaptersById;
        
        public Project Project { get; }
        public IReadOnlyDictionary<string, Character> CharactersById => _charactersById;
        public IReadOnlyDictionary<string, Chapter> ChaptersById => _chaptersById;
        
        internal DialogueGlobal(Project project, 
            Dictionary<string, Character> characters, Dictionary<string, Chapter> chapters)
        {
            Project = project;
            
            _charactersById = new Dictionary<string, Character>(characters);
            _chaptersById = new Dictionary<string, Chapter>(chapters);
        }
        
        public Character GetCharacter(string id)
        {
            return _charactersById[id];
        }
        
        public Chapter GetChapter(string id)
        {
            return _chaptersById[id];
        }
    }
}
