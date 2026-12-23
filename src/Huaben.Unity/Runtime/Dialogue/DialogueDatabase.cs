using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

#nullable enable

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
            string targetLineId,
            string text,
            string visibleIf,
            string enabledIf,
            bool once)
        {
            Index = index;
            TargetNodeIndex = targetNodeIndex;
            TargetLineId = targetLineId;
            Text = text;
            VisibleIf = visibleIf;
            EnabledIf = enabledIf;
            Once = once;
        }

        /// <summary>在 <see cref="DialogueDatabase.Options"/> 中的下标，也是传给 Choose 的值。</summary>
        public int Index { get; }

        internal int TargetNodeIndex { get; }
        internal string TargetLineId { get; }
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
        private DialogueGlobal _global;
        private DialogueGraph _graph;
        internal DialogueGlobal Global => _global;
        internal DialogueGraph Graph => _graph;
        
        private Random _random;
        private readonly List<DialogueOption> _options;
        /// <summary>当前等待选择时的选项列表；其他状态下为空。</summary>
        public IReadOnlyList<DialogueOption> Options => _options;
        private int _currentLineIndex = -1;
        
        /// <summary>当前节点下标，未开始或已结束时为 -1。</summary>
        internal int CurrentLineIndex => _currentLineIndex;
        
        private DialogueRunnerState _state = DialogueRunnerState.NotStarted;

        internal DialogueDatabase(DialogueGlobal global, DialogueGraph graph, 
            Locale locale, Locale fallbackLocale, int maxOptionCount = 5)
        {
            _global = global;
            _graph = graph;
            Locale = locale;
            FallbackLocale = fallbackLocale;
            
            _options = new List<DialogueOption>(maxOptionCount);
            
            _random = new Random(); // TODO: 升级为 unity 7 后改为 Random.Shared
        }
        public Locale Locale { get; }
        public Locale FallbackLocale { get; }
        public DialogueRunnerState State => _state;
        public string ProjectName => _global.Project.Name;
        public string CurrentChapterId => _graph.Chapter.Id;
        public string CurrentChapterTitle => _graph.Chapter.Title.Value;

        internal Line CurrentLine => _graph.GetLine(_currentLineIndex);

        public string CurrentText => CurrentLine.Text.Value;

        internal Character? CurrentSpeaker
        {
            get
            {
                string speakerId = CurrentLine.CharacterId;
                if (string.IsNullOrEmpty(speakerId)) return null;
                return _global.GetCharacter(speakerId);
            }
        }

        public string CurrentSpeakerName => CurrentSpeaker?.Name.Value ?? string.Empty;
        public string CurrentSpeakerColor => CurrentSpeaker?.Color ?? string.Empty;

        public bool HasCurrentLine => _currentLineIndex >= 0 && _currentLineIndex < _graph.NodeCount;
        public bool IsCurrentLineEnd => CurrentLine.FlowType == LineFlowType.End;

        /// <summary>按台词业务 ID 直接进入一个节点。</summary>
        public void StartLine(string lineId)
        {
            EnterNode(_graph.IndexOf(lineId));
        }

        /// <summary>按场景业务 ID 从其入口台词开始。</summary>
        public void StartScene(string sceneId)
        {
            Scene scene = _graph.GetScene(sceneId);
            StartLine(scene.EntryLineId);
        }

        /// <summary>
        /// 沿当前台词的非选择走向推进。
        /// 返回 true 表示进入了下一个节点；等待选择、已结束、未开始或推进失败时返回 false。
        /// </summary>
        public bool Advance()
        {
            if (State != DialogueRunnerState.ShowingLine) return false;
            
            switch (CurrentLine.FlowType)
            {
                case LineFlowType.Next:
                {
                    ReadOnlySpan<int> successors = _graph.Successors(_currentLineIndex);
                    EnterNode(successors[0]);
                    return true;
                }

                case LineFlowType.Random:
                {
                    ReadOnlySpan<int> successors = _graph.Successors(_currentLineIndex);
                    EnterNode(successors[_random.Next(successors.Length)]);
                    return true;
                }

                case LineFlowType.End:
                    _currentLineIndex = -1;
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
            if (_state != DialogueRunnerState.WaitingForChoice) return false;
            
            if (optionIndex < 0 || optionIndex >= _options.Count) return false;

            EnterNode(_options[optionIndex].TargetNodeIndex);
            return true;
        }

        /// <summary>
        /// 替换当前章节图并重置推进状态。新章节必须存在于当前 DialogueGlobal。
        /// </summary>
        internal bool RebuildChapter(DialogueGraph graph)
        {
            _graph = graph;
            ResetState();
            return true;
        }

        /// <summary>清空当前节点、选项并回到未开始状态。</summary>
        public void ResetState()
        {
            _currentLineIndex = -1;
            _options.Clear();
            _state = DialogueRunnerState.NotStarted;
        }

        /// <summary>
        /// 进入一个台词节点并根据其 FlowType 设置状态。若是 Choice，则构建选项列表。
        /// </summary>
        private void EnterNode(int lineIndex)
        {
            _currentLineIndex = lineIndex;
            _options.Clear();

            if (CurrentLine.FlowType == LineFlowType.Choice)
            {
                _state = DialogueRunnerState.WaitingForChoice;
                BuildOptions();
            }
            else
            {
                _state = DialogueRunnerState.ShowingLine;
            }
        }

        private void BuildOptions()
        {
            ReadOnlySpan<int> successors = _graph.Successors(_currentLineIndex);
            for (int i = 0; i < successors.Length; i++)
            {
                int targetNodeIndex = successors[i];
                Line target = _graph.GetLine(targetNodeIndex);
                
                _options.Add(new DialogueOption(
                    i,
                    targetNodeIndex,
                    target.Id,
                    target.Text.Value,
                    target.VisibleIf,
                    target.EnabledIf,
                    target.Once));
            }
        }
    }
}
