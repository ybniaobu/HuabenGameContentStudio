using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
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
        
        private readonly Dictionary<string, Scene> _sceneById;
        
        private readonly List<Line> _lines;
        private readonly Dictionary<string, int> _lineIndexById;
        private readonly ILineAdjacency _lineAdjacency;
        
        public int NodeCount => _lines.Count;
        public int EdgeCount => _lineAdjacency.EdgeCount;

        internal DialogueGraph(Chapter chapter, List<Line> lines, 
            Dictionary<string, int> lineIndexById, Dictionary<string, Scene> sceneById,
            ILineAdjacency lineAdjacency)
        {
            Chapter = chapter;
            _lines = lines;
            _lineIndexById = lineIndexById;
            _sceneById = sceneById;
            _lineAdjacency = lineAdjacency;
        }

        public int IndexOf(string lineId) => _lineIndexById[lineId];

        public Line GetLine(int nodeIndex) => _lines[nodeIndex];

        public Scene GetScene(string sceneId) => _sceneById[sceneId];

        public ReadOnlySpan<int> Successors(int nodeIndex) => _lineAdjacency.Successors(nodeIndex);

        public int OutDegree(int nodeIndex) => _lineAdjacency.OutDegree(nodeIndex);
    }
}
