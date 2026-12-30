using System;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 台词出边邻接结构，提供按台词节点的下标查询后继节点。
    /// </summary>
    /// <remarks>
    /// 节点下标由加载阶段根据排序后的 <c>lines</c> 确定，并在当前图的生命周期内保持不变。
    /// 具体存储可以是 CSR、邻接表或其它实现。
    /// </remarks>
    internal interface ILineAdjacency
    {
        /// <summary>
        /// 获取指定台词节点的后继节点下标集合视图。
        /// </summary>
        /// <param name="nodeIndex">台词节点下标，范围为 [0, 节点总数)。</param>
        /// <returns>
        /// 按 <c>line_links</c> 顺序排列的后继节点下标集合视图，没有出边时返回空 Span。
        /// </returns>
        ReadOnlySpan<int> Successors(int nodeIndex);
    }
}
