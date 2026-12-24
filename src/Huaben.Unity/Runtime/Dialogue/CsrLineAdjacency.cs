using System;
using System.Collections.Generic;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 使用 CSR（Compressed Sparse Row）存储台词出边。
    /// </summary>
    /// TODO： Unity 7 后，新增 DictionaryLineAdjacency
    internal sealed class CsrLineAdjacency : ILineAdjacency
    {
        private readonly int _nodeCount;
        private readonly int[] _successorOffsets; // CSR RowPtr
        private readonly int[] _successorIndices; // CSR ColIdx

        internal CsrLineAdjacency(int nodeCount, List<int> successorOffsets, List<int> successorIndices)
        {
            _nodeCount = nodeCount < 0 ? 0 : nodeCount;
            _successorOffsets = successorOffsets.ToArray(); // TODO: Unity 7 后，去掉 ToArray()，把 _successorOffsets 改为 List<int>
            _successorIndices = successorIndices.ToArray(); // TODO: Unity 7 后，去掉 ToArray()，把 _successorIndices 改为 List<int>
        }

        public int EdgeCount => _successorIndices.Length;

        public ReadOnlySpan<int> Successors(int nodeIndex)
        {
            if (!TryGetRange(nodeIndex, out int start, out int length))
            {
                return ReadOnlySpan<int>.Empty;
            }

            return new ReadOnlySpan<int>(_successorIndices, start, length);
        }

        public int OutDegree(int nodeIndex)
        {
            return TryGetRange(nodeIndex, out _, out int length) ? length : 0;
        }

        private bool TryGetRange(int nodeIndex, out int start, out int length)
        {
            start = 0;
            length = 0;

            if (nodeIndex < 0 || nodeIndex >= _nodeCount ||
                _successorOffsets.Length != _nodeCount + 1)
            {
                return false;
            }

            start = _successorOffsets[nodeIndex];
            int end = _successorOffsets[nodeIndex + 1];
            if (start < 0 || end < start || end > _successorIndices.Length)
            {
                return false;
            }

            length = end - start;
            return true;
        }
    }
}
