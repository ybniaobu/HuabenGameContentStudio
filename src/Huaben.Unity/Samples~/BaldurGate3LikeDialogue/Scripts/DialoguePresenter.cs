using System.Collections.Generic;
using Huaben.Unity.Dialogue.Models;
using UnityEngine;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 对话的 Presenter。
    /// View 的点击事件由 Presenter 转交 Model，Presenter 再把 Model 的当前业务变化同步到 View。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Dialogue Presenter")]
    [DisallowMultipleComponent]
    public sealed class DialoguePresenter : MonoBehaviour
    {
        /// <summary>
        /// DialogueController 本质上是 Model 的服务端，负责初始化 DialogueRunner 并提供给 Presenter 使用。
        /// </summary>
        [SerializeField] private DialogueController controller = null!;
        [SerializeField] private DialogueView view = null!;

        private DialogueRunner _runner = null!;

        /// <summary>
        /// 订阅 View 与 Model（DialogueRunner）的事件。调用前 DialogueController 已完成初始化。
        /// </summary>
        public void Bind()
        {
            _runner = controller.Dialogue!;

            view.AdvanceClicked += HandleAdvanceClicked;
            view.OptionClicked += HandleOptionClicked;

            _runner.EnterLine += HandleEnterLine;
            _runner.EnterChoice += HandleEnterChoice;
            _runner.ExitChoice += HandleExitChoice;
        }

        /// <summary>
        /// 取消全部事件订阅。
        /// </summary>
        public void Unbind()
        {
            view.AdvanceClicked -= HandleAdvanceClicked;
            view.OptionClicked -= HandleOptionClicked;

            _runner.EnterLine -= HandleEnterLine;
            _runner.EnterChoice -= HandleEnterChoice;
            _runner.ExitChoice -= HandleExitChoice;
        }

        /// <summary>
        /// 点击对话正文时推进当前台词；不在 ShowingLine 状态时忽略。
        /// </summary>
        private void HandleAdvanceClicked()
        {
            _runner.TryAdvance();
        }

        /// <summary>
        /// 点击选项时交由 Runner 选择对应下标，界面刷新由 Runner 事件驱动。
        /// </summary>
        private void HandleOptionClicked(int optionIndex)
        {
            _runner.TryChoose(optionIndex);
        }

        private void HandleEnterLine(Line line)
        {
            Character? speaker = _runner.CurrentSpeaker;
            view.ShowLine(speaker?.Name.Value, speaker?.Color, line.Text.Value);
        }

        private void HandleEnterChoice(IReadOnlyList<Line> options)
        {
            view.ShowChoices(options);
        }

        private void HandleExitChoice()
        {
            view.HideChoices();
        }
    }
}
