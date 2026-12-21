using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 某一章加载后的完整运行时数据，包含邻接表索引。
    /// 加载完成后不可变，只由运行时读取。
    /// </summary>
    public sealed class DialogueGraph
    {
        private readonly LineInfo[] _lines;
        private readonly SceneInfo[] _scenes;
        private readonly int[] _rowPtr;
        private readonly int[] _colIdx;
        private readonly long[] _edgeUids;
        private readonly Dictionary<string, int> _lineIndexById;
        private readonly Dictionary<string, SceneInfo> _sceneById;

        public long ChapterUid { get; }
        public string ChapterId { get; }
        public string Title { get; }

        public IReadOnlyList<LineInfo> Lines => _lines;
        public IReadOnlyList<SceneInfo> Scenes => _scenes;
        public IReadOnlyList<int> RowPtr => _rowPtr;
        public IReadOnlyList<int> ColIdx => _colIdx;
        public IReadOnlyList<long> EdgeUids => _edgeUids;

        public int NodeCount => _lines.Length;
        public int EdgeCount => _colIdx.Length;

        internal DialogueGraph(
            ChapterInfo chapter,
            LineInfo[] lines,
            SceneInfo[] scenes,
            int[] rowPtr,
            int[] colIdx,
            long[] edgeUids)
        {
            ChapterUid = chapter == null ? 0L : chapter.Uid;
            ChapterId = chapter == null ? string.Empty : chapter.Id;
            Title = chapter == null ? string.Empty : chapter.Title;

            _lines = lines ?? Array.Empty<LineInfo>();
            _scenes = scenes ?? Array.Empty<SceneInfo>();
            _rowPtr = rowPtr ?? new[] { 0 };
            _colIdx = colIdx ?? Array.Empty<int>();
            _edgeUids = edgeUids ?? Array.Empty<long>();

            _lineIndexById = new Dictionary<string, int>(_lines.Length, StringComparer.Ordinal);
            for (int i = 0; i < _lines.Length; i++)
            {
                LineInfo line = _lines[i];
                if (line != null && !string.IsNullOrEmpty(line.Id) && !_lineIndexById.ContainsKey(line.Id))
                    _lineIndexById.Add(line.Id, i);
            }

            _sceneById = new Dictionary<string, SceneInfo>(_scenes.Length, StringComparer.Ordinal);
            for (int i = 0; i < _scenes.Length; i++)
            {
                SceneInfo scene = _scenes[i];
                if (scene != null && !string.IsNullOrEmpty(scene.Id) && !_sceneById.ContainsKey(scene.Id))
                    _sceneById.Add(scene.Id, scene);
            }
        }

        public bool TryIndexOf(string lineId, out int index)
        {
            if (string.IsNullOrEmpty(lineId))
            {
                index = -1;
                return false;
            }

            return _lineIndexById.TryGetValue(lineId, out index);
        }

        public bool TryGetLine(int nodeIndex, out LineInfo line)
        {
            if (nodeIndex < 0 || nodeIndex >= _lines.Length)
            {
                line = null;
                return false;
            }

            line = _lines[nodeIndex];
            return line != null;
        }

        /// <summary>
        /// 返回某节点的全部后继节点下标，对应 line_links[from] 的数组顺序。
        /// 下标无效时返回空 Span。
        /// </summary>
        public ReadOnlySpan<int> Successors(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _lines.Length || _rowPtr.Length != _lines.Length + 1)
                return ReadOnlySpan<int>.Empty;

            int start = _rowPtr[nodeIndex];
            int length = _rowPtr[nodeIndex + 1] - start;
            return new ReadOnlySpan<int>(_colIdx, start, length);
        }

        /// <summary>节点下标无效时返回 0。</summary>
        public int OutDegree(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _lines.Length || _rowPtr.Length != _lines.Length + 1)
                return 0;

            return _rowPtr[nodeIndex + 1] - _rowPtr[nodeIndex];
        }

        public bool TryGetEdgeUid(int nodeIndex, int localEdgeIndex, out long edgeUid)
        {
            edgeUid = 0;
            if (nodeIndex < 0 || nodeIndex >= _lines.Length || _rowPtr.Length != _lines.Length + 1)
                return false;

            int start = _rowPtr[nodeIndex];
            int degree = _rowPtr[nodeIndex + 1] - start;
            if (localEdgeIndex < 0 || localEdgeIndex >= degree ||
                start + localEdgeIndex < 0 || start + localEdgeIndex >= _edgeUids.Length)
            {
                return false;
            }

            edgeUid = _edgeUids[start + localEdgeIndex];
            return true;
        }

        public bool TryGetScene(string sceneId, out SceneInfo scene)
        {
            if (string.IsNullOrEmpty(sceneId))
            {
                scene = null;
                return false;
            }

            return _sceneById.TryGetValue(sceneId, out scene);
        }
    }
}
