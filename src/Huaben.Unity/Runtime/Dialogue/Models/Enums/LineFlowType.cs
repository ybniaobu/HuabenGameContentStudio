namespace Huaben.Unity.Dialogue.Models
{
    internal enum LineFlowType
    {
        /// <summary>
        /// 下一句
        /// </summary>
        Next,
        
        /// <summary>
        /// 分支选项选择
        /// </summary>
        Choice,
        
        /// <summary>
        /// 随机选择
        /// </summary>
        Random,
        
        /// <summary>
        /// 场景结束
        /// </summary>
        End
    }
}
