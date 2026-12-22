using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 某一章加载后的完整运行时数据。
    /// 邻接关系通过 <see cref="ILineAdjacency"/> 查询，当前由 CSR 实现。
    /// </summary>
    internal sealed class DialogueGraph
    {
        public Chapter Chapter { get; }
        
        private readonly Scene[] _scenes;
        public IReadOnlyList<Scene> Scenes => _scenes;
        private readonly Dictionary<string, Scene> _sceneById;
        
        private readonly Line[] _lines;
        public IReadOnlyList<Line> Lines => _lines;
        private readonly Dictionary<string, int> _lineIndexById;
        
        private readonly ILineAdjacency _lineAdjacency;
        
        

        public int NodeCount => _lines.Length;
        public int EdgeCount => _lineAdjacency.EdgeCount;

        internal DialogueGraph(Chapter chapter, Line[] lines, Scene[] scenes, ILineAdjacency lineAdjacency)
        {
            Chapter = chapter;
            _lines = lines;
            _scenes = scenes;
            _lineAdjacency = lineAdjacency;

            _lineIndexById = new Dictionary<string, int>(_lines.Length, StringComparer.Ordinal);
            for (int i = 0; i < _lines.Length; i++)
            {
                Line line = _lines[i];
                if (!string.IsNullOrEmpty(line.Id) && !_lineIndexById.ContainsKey(line.Id))
                    _lineIndexById.Add(line.Id, i);
            }

            _sceneById = new Dictionary<string, Scene>(_scenes.Length, StringComparer.Ordinal);
            for (int i = 0; i < _scenes.Length; i++)
            {
                Scene scene = _scenes[i];
                if (!string.IsNullOrEmpty(scene.Id) && !_sceneById.ContainsKey(scene.Id))
                    _sceneById.Add(scene.Id, scene);
            }
        }

        public int IndexOf(string lineId)
        {
            return _lineIndexById[lineId]; // throw if not found
        }
        
        public Line GetLine(int nodeIndex)
        {
            return _lines[nodeIndex];
        }
        
        public Scene GetScene(string sceneId)
        {
            return _sceneById[sceneId];
        }

        /// <summary>
        /// 返回某节点的全部后继节点下标，对应 line_links[from] 的数组顺序。
        /// 下标无效时返回空 Span。
        /// </summary>
        public ReadOnlySpan<int> Successors(int nodeIndex)
        {
            return _lineAdjacency.Successors(nodeIndex);
        }

        /// <summary>节点下标无效时返回 0。</summary>
        public int OutDegree(int nodeIndex)
        {
            return _lineAdjacency.OutDegree(nodeIndex);
        }
    }
}
