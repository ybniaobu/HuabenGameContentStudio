using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    public sealed class DialogueGlobal
    {
        public ProjectInfo Project { get; }
        public IReadOnlyDictionary<long, CharacterInfo> CharactersByUid { get; }
        public IReadOnlyDictionary<long, ChapterInfo> ChaptersByUid { get; }
        
        internal DialogueGlobal(
            ProjectInfo project,
            IReadOnlyDictionary<long, CharacterInfo> charactersByUid,
            IReadOnlyDictionary<long, ChapterInfo> chaptersByUid)
        {
            Project = project;
            CharactersByUid = charactersByUid;
            ChaptersByUid = chaptersByUid;
        }
        
        public bool TryGetCharacter(long uid, out CharacterInfo character)
        {
            return CharactersByUid.TryGetValue(uid, out character);
        }
        
        public bool TryGetChapter(long uid, out ChapterInfo chapter)
        {
            return ChaptersByUid.TryGetValue(uid, out chapter);
        }
    }
}
