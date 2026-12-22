using System;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 台词出边索引：按节点下标查询后继节点。
    /// 具体存储可以是 CSR、邻接字典或其他实现。
    /// </summary>
    internal interface ILineAdjacency
    {
        int EdgeCount { get; }

        ReadOnlySpan<int> Successors(int nodeIndex);

        int OutDegree(int nodeIndex);
    }
}
