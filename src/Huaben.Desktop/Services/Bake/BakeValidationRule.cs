namespace Huaben.Desktop.Services;

public enum BakeValidationRule
{
    /// <summary>
    /// 章节标题不能为空。
    /// </summary>
    ChapterTitleRequired,
    
    /// <summary>
    /// 人物姓名不能为空。
    /// </summary>
    CharacterNameRequired,
    /// <summary>
    /// 角色未被任何台词引用时警告，提醒删除未使用的角色。
    /// </summary>
    CharacterUnused,
    
    /// <summary>
    /// 1. 场景的章节归属为空则警告
    /// <br/> 2. 场景的章节归属不为空，则必须存在于章节表中。
    /// </summary>
    SceneChapterRequired,
    /// <summary>
    /// 场景的入口台词不能为空，且存在于台词表中。
    /// </summary>
    SceneEntryLineRequired,
    /// <summary>
    /// 场景的入口台词必须匹配场景的章节和场景归属。
    /// </summary>
    SceneEntryLineReferenceMatch,
    
    /// <summary>
    /// 1. 台词的章节归属为空则警告
    /// <br/> 2. 台词的章节归属不为空，则必须存在于章节表中。
    /// </summary>
    LineChapterRequired,
    /// <summary>
    /// 1. 台词的场景归属为空则警告
    /// <br/> 2. 台词的场景归属不为空，则必须存在于场景表中。
    /// </summary>
    LineSceneRequired,
    /// <summary>
    /// 台词的场景归属对应的章节必须匹配台词的章节归属。
    /// </summary>
    LineSceneReferenceMatch,
    /// <summary>
    /// 1. 表现类型为“选项”时，台词的文本内容不能为空。
    /// <br/> 2. 表现类型为“演出”、“事件”时，台词的文本内容不为空则警告。
    /// </summary>
    LineDisplayTypeConsistency,
    /// <summary>
    /// 1. 流向类型为“下一句”时，仅有一条出边，且目标台词的表现类型必须不是“选项”。
    /// <br/> 2. 流向类型为“选项”或“随机”时，至少有一条出边，且目标台词的表现类型必须是“选项”。
    /// <br/> 3. 流向类型为“结束”时，没有出边。
    /// </summary>
    LineFlowTypeConsistency,
    /// <summary>
    /// 台词状态不允许为草稿、校对或等待，必须为完成
    /// </summary>
    LineStatus,
    /// <summary>
    /// 1. 同一场景的台词必须能从入口台词到达，若存在不在台词树中的台词，则警告
    /// 2. 所有没有出边的最终节点必须是 end，且入口台词必须能到达流向类型为“结束”的台词，否则错误。
    /// </summary>
    LineGraphReachability,
    
    /// <summary>
    /// 自循环
    /// </summary>
    LineLinkSelfLoop,
    /// <summary>
    /// 顺序必须唯一且连续，且大于等于 1
    /// </summary>
    LineLinkSequence
}
