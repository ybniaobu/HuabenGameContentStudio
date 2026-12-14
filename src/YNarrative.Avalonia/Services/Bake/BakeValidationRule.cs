namespace YNarrative.Avalonia.Services;

public enum BakeValidationRule
{
    /// <summary>
    /// 重复 UID。
    /// </summary>
    DuplicateUid,
    
    /// <summary>
    /// 重复的业务 ID。
    /// </summary>
    DuplicateBusinessId,
    
    
    ProjectSettings,
    
    ChapterData,
    
    CharacterData,
    
    SceneData,
    
    SceneEntryLine,
    
    SceneLinks,
    
    LineReferences,
    
    LineFlow,
    
    OptionFields,
    
    LineLinks,
    
    Geometry,
    
    ColorFormat
}