using System;
using System.Collections.Generic;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 使用 CSR（Compressed Sparse Row）存储台词出边。
    /// </summary>
    internal sealed class CsrLineAdjacency : ILineAdjacency
    {
        private readonly int _nodeCount;
        private readonly int[] _successorOffsets; // CSR RowPtr
        private readonly int[] _successorIndices; // CSR ColIdx

        internal CsrLineAdjacency(int nodeCount, int[] successorOffsets, int[] successorIndices)
        {
            _nodeCount = nodeCount < 0 ? 0 : nodeCount;
            _successorOffsets = successorOffsets ?? Array.Empty<int>();
            _successorIndices = successorIndices ?? Array.Empty<int>();
        }

        public int EdgeCount => _successorIndices.Length;

        /// <summary>
        /// 将每个节点的出边列表（值为目标节点下标）压缩为 CSR。
        /// </summary>
        internal static CsrLineAdjacency Build(IReadOnlyList<List<int>> outgoing)
        {
            int nodeCount = outgoing?.Count ?? 0;
            int[] successorOffsets = new int[nodeCount + 1];

            for (int i = 0; i < nodeCount; i++)
            {
                successorOffsets[i + 1] = successorOffsets[i] + (outgoing![i]?.Count ?? 0);
            }

            int edgeCount = successorOffsets[nodeCount];
            int[] successorIndices = new int[edgeCount];
            int cursor = 0;

            for (int i = 0; i < nodeCount; i++)
            {
                List<int> edges = outgoing![i];
                if (edges == null)
                {
                    continue;
                }

                for (int j = 0; j < edges.Count; j++)
                {
                    successorIndices[cursor] = edges[j];
                    cursor++;
                }
            }

            return new CsrLineAdjacency(nodeCount, successorOffsets, successorIndices);
        }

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
