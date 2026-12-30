using System;
using System.Collections.Generic;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 使用 CSR（Compressed Sparse Row）存储台词出边。
    /// </summary>
    internal sealed class CsrLineAdjacency : ILineAdjacency
    {
        private readonly int[] _successorOffsets; // CSR RowPtr
        private readonly int[] _successorIndices; // CSR ColIdx

        internal CsrLineAdjacency(int[] successorOffsets, List<int> successorIndices)
        {
            _successorOffsets = successorOffsets;
            _successorIndices = successorIndices.ToArray(); // TODO: Unity 7 后，去掉 ToArray()，把 _successorIndices 改为 List<int>
        }

        /// <inheritdoc/>
        public ReadOnlySpan<int> Successors(int nodeIndex)
        {
            GetRange(nodeIndex, out int start, out int length);
            return new ReadOnlySpan<int>(_successorIndices, start, length);
        }

        private void GetRange(int nodeIndex, out int start, out int length)
        {
            start = _successorOffsets[nodeIndex];
            int end = _successorOffsets[nodeIndex + 1];
            length = end - start;
        }
    }
}
