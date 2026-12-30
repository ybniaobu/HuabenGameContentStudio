using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 某一章加载后的只读运行时图数据。
    /// </summary>
    /// <remarks>
    /// 保存当前章节、场景字典、按节点下标排列的台词列表和业务 ID 索引，
    /// 并通过 <see cref="ILineAdjacency"/> 查询台词出边。
    /// 实例创建后不再修改，数据完整性由烘焙和图表构建阶段保证，这里不做校验。
    /// </remarks>
    internal sealed class DialogueGraph
    {
        public Chapter Chapter { get; }
        
        private readonly Dictionary<string, Scene> _sceneById;
        
        private readonly List<Line> _lines;
        private readonly Dictionary<string, int> _lineIndexById;
        
        private readonly ILineAdjacency _lineAdjacency;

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
        
        /// <summary>
        /// 按场景业务 ID 获取场景。
        /// </summary>
        public Scene GetScene(string sceneId) => _sceneById[sceneId];

        /// <summary>
        /// 将台词业务 ID 转换为台词节点下标。
        /// </summary>
        public int IndexOf(string lineId) => _lineIndexById[lineId];

        /// <summary>
        /// 按台词节点下标获取台词。
        /// </summary>
        public Line GetLine(int nodeIndex) => _lines[nodeIndex];
        
        /// <summary>
        /// 按台词业务 ID 获取台词。
        /// </summary>
        public Line GetLine(string lineId) => _lines[_lineIndexById[lineId]];

        /// <summary>
        /// 获取指定台词节点的所有后继台词节点下标。
        /// </summary>
        public ReadOnlySpan<int> Successors(int nodeIndex) => _lineAdjacency.Successors(nodeIndex);
    }
}
