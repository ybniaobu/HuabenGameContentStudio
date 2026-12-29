using System;
using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 当前对话推进状态。
    /// </summary>
    public enum DialogueState
    {
        /// <summary>
        /// 尚未开始对话。
        /// </summary>
        NotStarted,
        
        /// <summary>
        /// 当前正在显示台词，等待玩家点击或自动推进。
        /// </summary>
        ShowingLine,
        
        /// <summary>
        /// 当前正在等待玩家选择选项，等待玩家点击。
        /// </summary>
        WaitingForChoice,
        
        /// <summary>
        /// 当前对话已达到 End 节点。
        /// </summary>
        Completed
    }
    
    /// <summary>
    /// 当前对话运行库：持有全局数据、当前章节图和推进状态。
    /// 只保存本次运行的可变状态，不修改图，可重建章节并重置状态。
    /// </summary>
    public sealed class DialogueRunner
    {
        internal DialogueGlobal Global { get; private set; }
        internal DialogueGraph Graph { get; private set; }
        
        private readonly Random _random;
        
        internal DialogueRunner(DialogueGlobal global, DialogueGraph graph, int optionCapacity = 5)
        {
            Global = global;
            Graph = graph;
            _options = new List<Line>(optionCapacity);
            
            _random = new Random(); // TODO: 升级为 unity 7 后改为 Random.Shared
        }
        
        /// <summary>
        /// 当前对话推进状态，默认为 NotStarted 尚未开始。
        /// </summary>
        public DialogueState State { get; private set; } = DialogueState.NotStarted;
        
        /// <summary>
        /// 当前台词节点在章节图中的下标，-1 表示未开始或已结束。
        /// </summary>
        private int _currentLineIndex = -1;
        
        /// <summary>
        /// 当前台词节点的选项列表，等待玩家选择时使用。非等待选择状态时为空。
        /// </summary>
        private readonly List<Line> _options;
        
        /// <summary>
        /// 每次进入新台词时触发，订阅方可刷新界面显示当前台词。
        /// </summary>
        public event Action<Line>? EnterLine;
        
        /// <summary>
        /// 当进入等待玩家选择状态时触发，参数为当前台词节点的选项列表。
        /// </summary>
        /// <remarks>
        /// 事件参数是内部选项列表的只读列表，会在选择或重置后被清空，订阅方不应长期保存该列表引用。
        /// </remarks>
        public event Action<IReadOnlyList<Line>>? EnterChoice;
        
        /// <summary>
        /// 当离开等待玩家选择状态时触发。
        /// </summary>
        public event Action? ExitChoice;
        
        /// <summary>
        /// 当当前对话场景推进到 End 节点并进入 Completed 状态时触发。
        /// </summary>
        public event Action? EndScene;
        
        /// <summary>
        /// 当前对话项目。
        /// </summary>
        public Project CurrentProject => Global.Project;
        
        /// <summary>
        /// 当前章节模型。
        /// </summary>
        public Chapter CurrentChapter => Graph.Chapter;
        
        /// <summary>
        /// 当前台词模型。
        /// </summary>
        public Line CurrentLine => Graph.GetLine(_currentLineIndex);
        
        /// <summary>
        /// 当前台词的角色模型，若无角色则为 null。
        /// </summary>
        public Character? CurrentSpeaker
        {
            get
            {
                string speakerId = CurrentLine.CharacterId;
                if (string.IsNullOrEmpty(speakerId)) return null;
                return Global.GetCharacter(speakerId);
            }
        }

        /// <summary>
        /// 按台词业务 ID 进入指定台词节点。
        /// </summary>
        public void StartLine(string lineId)
        {
            EnterNode(Graph.IndexOf(lineId));
        }

        /// <summary>
        /// 按场景业务 ID 从其入口台词开始。
        /// </summary>
        public void StartScene(string sceneId)
        {
            Scene scene = Graph.GetScene(sceneId);
            StartLine(scene.EntryLineId);
        }

        /// <summary>
        /// 沿当前台词的走向推进。Next/Random 进入后继台词，Choice 进入等待选择，End 进入完成状态。
        /// 当前不在 ShowingLine 状态时抛出异常。
        /// </summary>
        /// <exception cref="InvalidOperationException">当前不在 ShowingLine 状态无法推进时抛出。</exception>
        public void Advance()
        {
            if (State != DialogueState.ShowingLine) 
                throw new InvalidOperationException("当前不在 ShowingLine 状态，无法推进。");

            switch (CurrentLine.FlowType)
            {
                case LineFlowType.Next:
                {
                    ReadOnlySpan<int> successors = Graph.Successors(_currentLineIndex);
                    EnterNode(successors[0]);
                    break;
                }

                case LineFlowType.Random:
                {
                    ReadOnlySpan<int> successors = Graph.Successors(_currentLineIndex);
                    EnterNode(successors[_random.Next(successors.Length)]);
                    break;
                }

                case LineFlowType.Choice:
                {
                    State = DialogueState.WaitingForChoice;
                    BuildOptions();
                    EnterChoice?.Invoke(_options);
                    break;
                }

                case LineFlowType.End:
                {
                    _currentLineIndex = -1;
                    State = DialogueState.Completed;
                    EndScene?.Invoke();
                    break;
                }

                default:
                    throw new InvalidOperationException($"未知的 FlowType：{CurrentLine.FlowType}");
            }
        }

        /// <summary>
        /// 沿当前台词的走向推进。Next/Random 进入后继台词，Choice 进入等待选择，End 进入完成状态时返回 true。
        /// 当前不在 ShowingLine 或 FlowType 未知时返回 false。
        /// </summary>
        public bool TryAdvance()
        {
            if (State != DialogueState.ShowingLine) return false;
            
            switch (CurrentLine.FlowType)
            {
                case LineFlowType.Next:
                {
                    ReadOnlySpan<int> successors = Graph.Successors(_currentLineIndex);
                    EnterNode(successors[0]);
                    return true;
                }

                case LineFlowType.Random:
                {
                    ReadOnlySpan<int> successors = Graph.Successors(_currentLineIndex);
                    EnterNode(successors[_random.Next(successors.Length)]);
                    return true;
                }

                case LineFlowType.Choice:
                {
                    State = DialogueState.WaitingForChoice;
                    BuildOptions();
                    EnterChoice?.Invoke(_options);
                    return true;
                }

                case LineFlowType.End:
                {
                    _currentLineIndex = -1;
                    State = DialogueState.Completed;
                    EndScene?.Invoke();
                    return true;
                }

                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 选择一项选项，同时进入对应的 option 的后续台词节点。
        /// 当前不在等待选择或下标无效时抛出异常。
        /// </summary>
        /// <exception cref="InvalidOperationException">当前不在等待选择状态时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">选项下标无效时抛出。</exception>
        public void Choose(int optionIndex)
        {
            if (State != DialogueState.WaitingForChoice) 
                throw new InvalidOperationException("当前不在等待选择状态。");
            
            int optionNodeIndex = Graph.IndexOf(_options[optionIndex].Id);
            _currentLineIndex = optionNodeIndex;
            State = DialogueState.ShowingLine; // 这里不触发 EnterLine，因为后续会立即调用 Advance() 触发 EnterLine
            
            _options.Clear();
            ExitChoice?.Invoke();
            
            Advance();
        }

        /// <summary>
        /// 选择一项选项，同时进入对应的 option 的后续台词节点。
        /// 当前不在等待选择或下标无效时返回 false，不会抛出异常。
        /// </summary>
        public bool TryChoose(int optionIndex)
        {
            if (State != DialogueState.WaitingForChoice) return false;
            
            if (optionIndex < 0 || optionIndex >= _options.Count) return false;

            int optionNodeIndex = Graph.IndexOf(_options[optionIndex].Id);
            _currentLineIndex = optionNodeIndex;
            State = DialogueState.ShowingLine; // 这里不触发 EnterLine，因为后续会立即调用 TryAdvance() 触发 EnterLine
            
            _options.Clear();
            ExitChoice?.Invoke();
            
            return TryAdvance();
        }

        /// <summary>
        /// 进入一个台词节点，进入后状态为 ShowingLine
        /// </summary>
        private void EnterNode(int lineIndex)
        {
            _currentLineIndex = lineIndex;
            State = DialogueState.ShowingLine;
            EnterLine?.Invoke(CurrentLine);
        }

        /// <summary>
        /// 构建当前台词节点的选项列表。
        /// </summary>
        private void BuildOptions()
        {
            ReadOnlySpan<int> optionNodeIndices = Graph.Successors(_currentLineIndex);

            foreach (int optionNodeIndex in optionNodeIndices)
            {
                Line option = Graph.GetLine(optionNodeIndex);
                _options.Add(option);
            }
        }
        
        /// <summary>
        /// 替换当前章节图并重置推进状态。新章节必须存在于当前 DialogueGlobal。
        /// </summary>
        internal void LoadNewChapter(DialogueGraph graph)
        {
            Graph = graph;
            ResetState();
        }

        /// <summary>
        /// 清空当前节点、选项并回到未开始状态。
        /// </summary>
        private void ResetState()
        {
            _currentLineIndex = -1;
            _options.Clear();
            State = DialogueState.NotStarted;
        }
    }
}
