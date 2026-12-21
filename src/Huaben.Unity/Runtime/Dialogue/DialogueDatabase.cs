using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    public enum DialogueRunnerState
    {
        NotStarted,
        ShowingLine,
        WaitingForChoice,
        Completed
    }

    /// <summary>
    /// 等待玩家选择时的一个选项。Text 已经在加载时按语言解析完成。
    /// </summary>
    public readonly struct DialogueOption
    {
        internal DialogueOption(
            int index,
            int targetNodeIndex,
            long targetLineUid,
            string targetLineId,
            long edgeUid,
            string text,
            string visibleIf,
            string enabledIf,
            bool once)
        {
            Index = index;
            TargetNodeIndex = targetNodeIndex;
            TargetLineUid = targetLineUid;
            TargetLineId = targetLineId;
            EdgeUid = edgeUid;
            Text = text;
            VisibleIf = visibleIf;
            EnabledIf = enabledIf;
            Once = once;
        }

        /// <summary>在 <see cref="DialogueDatabase.Options"/> 中的下标，也是传给 Choose 的值。</summary>
        public int Index { get; }

        public int TargetNodeIndex { get; }
        public long TargetLineUid { get; }
        public string TargetLineId { get; }
        public long EdgeUid { get; }
        public string Text { get; }
        public string VisibleIf { get; }
        public string EnabledIf { get; }
        public bool Once { get; }
    }

    /// <summary>
    /// 当前对话运行库：持有全局数据、当前章节图和推进状态。
    /// 只保存本次运行的可变状态，不修改 Graph；可重建章节并重置状态。
    /// 可预期的情况通过返回值报告，不抛异常。
    /// </summary>
    public sealed class DialogueDatabase
    {
        private readonly DialogueGlobal _global;
        private DialogueGraph _graph;
        private readonly Random _random;
        private readonly List<DialogueOption> _options = new List<DialogueOption>();
        private int _currentNodeIndex = -1;
        private DialogueRunnerState _state = DialogueRunnerState.NotStarted;

        public DialogueDatabase(
            DialogueGlobal global,
            DialogueGraph graph,
            Locale locale,
            Locale fallbackLocale,
            Random random = null)
        {
            _global = global;
            _graph = graph;
            Locale = locale;
            FallbackLocale = fallbackLocale;
            _random = random ?? new Random();
        }

        public DialogueGlobal Global => _global;
        public DialogueGraph Graph => _graph;
        public Locale Locale { get; }
        public Locale FallbackLocale { get; }
        public DialogueRunnerState State => _state;

        /// <summary>当前节点下标；未开始或已结束时为 -1。</summary>
        public int CurrentNodeIndex => _currentNodeIndex;

        public LineInfo CurrentLine
        {
            get
            {
                if (_graph == null || _currentNodeIndex < 0)
                    return null;

                return _graph.TryGetLine(_currentNodeIndex, out LineInfo line) ? line : null;
            }
        }

        public string CurrentText
        {
            get
            {
                LineInfo line = CurrentLine;
                return line == null ? string.Empty : line.Text;
            }
        }

        public CharacterInfo CurrentCharacter
        {
            get
            {
                LineInfo line = CurrentLine;
                if (_global == null || line == null || !line.CharacterUid.HasValue)
                    return null;

                return _global.TryGetCharacter(line.CharacterUid.Value, out CharacterInfo character)
                    ? character
                    : null;
            }
        }

        public string CurrentSpeakerName
        {
            get
            {
                CharacterInfo character = CurrentCharacter;
                return character == null ? string.Empty : character.Name;
            }
        }

        /// <summary>当前等待选择时的选项列表；其他状态下为空。</summary>
        public IReadOnlyList<DialogueOption> Options => _options;

        public bool HasCurrentLine => CurrentLine != null;

        public bool TryStart(string lineId)
        {
            return TryStartLine(lineId);
        }

        /// <summary>按台词业务 ID 直接进入一个节点。</summary>
        public bool TryStartLine(string lineId)
        {
            if (_graph == null || string.IsNullOrEmpty(lineId))
                return false;
            if (!_graph.TryIndexOf(lineId, out int nodeIndex))
                return false;

            return TryEnterNode(nodeIndex);
        }

        /// <summary>按场景业务 ID 从其入口台词开始。</summary>
        public bool TryStartScene(string sceneId)
        {
            if (_graph == null || string.IsNullOrEmpty(sceneId))
                return false;
            if (!_graph.TryGetScene(sceneId, out SceneInfo scene))
                return false;
            if (!_graph.TryIndexOf(scene.EntryLineId, out int nodeIndex))
                return false;

            return TryEnterNode(nodeIndex);
        }

        /// <summary>
        /// 沿当前台词的非选择走向推进。
        /// 返回 true 表示进入了下一个节点；等待选择、已结束、未开始或推进失败时返回 false。
        /// </summary>
        public bool Advance()
        {
            if (_state != DialogueRunnerState.ShowingLine ||
                _graph == null ||
                !_graph.TryGetLine(_currentNodeIndex, out LineInfo line))
            {
                return false;
            }

            switch (line.FlowType)
            {
                case LineFlowType.Next:
                {
                    ReadOnlySpan<int> successors = _graph.Successors(_currentNodeIndex);
                    if (successors.Length != 1)
                        return false;

                    return TryEnterNode(successors[0]);
                }

                case LineFlowType.Random:
                {
                    ReadOnlySpan<int> successors = _graph.Successors(_currentNodeIndex);
                    if (successors.Length == 0)
                        return false;

                    return TryEnterNode(successors[_random.Next(successors.Length)]);
                }

                case LineFlowType.End:
                    _currentNodeIndex = -1;
                    _options.Clear();
                    _state = DialogueRunnerState.Completed;
                    return false;

                default:
                    return false;
            }
        }

        /// <summary>
        /// 从当前等待选择的选项中选择一项，进入对应的 option 台词节点。
        /// 当前不在等待选择或下标无效时返回 false。
        /// </summary>
        public bool Choose(int optionIndex)
        {
            if (_state != DialogueRunnerState.WaitingForChoice)
                return false;
            if (optionIndex < 0 || optionIndex >= _options.Count)
                return false;

            return TryEnterNode(_options[optionIndex].TargetNodeIndex);
        }

        /// <summary>
        /// 替换当前章节图并重置推进状态。新章节必须存在于当前 DialogueGlobal。
        /// </summary>
        public bool RebuildChapter(DialogueGraph graph)
        {
            if (_global == null || graph == null || _global.ChaptersByUid == null)
                return false;
            if (graph.ChapterUid <= 0)
                return false;
            if (!_global.ChaptersByUid.TryGetValue(graph.ChapterUid, out ChapterInfo chapter) ||
                chapter == null)
            {
                return false;
            }
            if (!string.Equals(chapter.Id, graph.ChapterId, StringComparison.Ordinal))
                return false;

            _graph = graph;
            ResetState();
            return true;
        }

        /// <summary>保留当前章节图，清空当前节点、选项并回到未开始状态。</summary>
        public void ResetState()
        {
            _currentNodeIndex = -1;
            _options.Clear();
            _state = DialogueRunnerState.NotStarted;
        }

        private bool TryEnterNode(int nodeIndex)
        {
            if (_graph == null || !_graph.TryGetLine(nodeIndex, out LineInfo line))
                return false;

            _currentNodeIndex = nodeIndex;
            _options.Clear();

            if (line.FlowType == LineFlowType.Choice)
            {
                _state = DialogueRunnerState.WaitingForChoice;
                BuildOptions();
            }
            else
            {
                _state = DialogueRunnerState.ShowingLine;
            }

            return true;
        }

        private void BuildOptions()
        {
            ReadOnlySpan<int> successors = _graph.Successors(_currentNodeIndex);
            for (int i = 0; i < successors.Length; i++)
            {
                int targetNodeIndex = successors[i];
                if (!_graph.TryGetLine(targetNodeIndex, out LineInfo target))
                    continue;

                _graph.TryGetEdgeUid(_currentNodeIndex, i, out long edgeUid);
                _options.Add(new DialogueOption(
                    i,
                    targetNodeIndex,
                    target.Uid,
                    target.Id,
                    edgeUid,
                    target.Text,
                    target.VisibleIf,
                    target.EnabledIf,
                    target.Once));
            }
        }
    }
}
