using System;
using System.Collections.Generic;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 使用按节点下标索引的邻接表存储台词出边。
    /// </summary>
    internal sealed class ListLineAdjacency : ILineAdjacency
    {
        private readonly int[][] _successors; // TODO: Unity 7 后改为 List<int>[]，直接用 CollectionsMarshal.AsSpan
        
        internal ListLineAdjacency(List<int>[] successors)
        {
            _successors = new int[successors.Length][];

            for (int i = 0; i < successors.Length; i++)
            {
                int[] targets = successors[i].ToArray();
                _successors[i] = targets;
            }
        }
        
        /// <inheritdoc/>
        public ReadOnlySpan<int> Successors(int nodeIndex)
        {
            return new ReadOnlySpan<int>(_successors[nodeIndex]);
        }
    }
}