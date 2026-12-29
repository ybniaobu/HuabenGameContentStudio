using System;
using System.Collections.Generic;
using System.Text;
using Huaben.Unity.Dialogue.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 对话面板 View，挂在 DialoguePanel 上。
    /// 只负责显示文本和选项、复用选项按钮，以及把用户操作转换为事件。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Dialogue View")]
    [DisallowMultipleComponent]
    public sealed class DialogueView : UIView
    {
        [Header("Subviews")]
        [SerializeField] private Button contentButton = null!;
        [SerializeField] private TMP_Text lineText = null!;
        [SerializeField] private RectTransform optionList = null!;
        
        [Header("Prefabs")]
        [SerializeField] private DialogueOption optionPrefab = null!;

        [Header("Settings")]
        [SerializeField] private int optionPoolPrewarmCount = 5;

        private readonly List<DialogueOption> _optionInstances = new List<DialogueOption>(5);
        private readonly Stack<DialogueOption> _optionPool = new Stack<DialogueOption>(5);
        
        private readonly StringBuilder _textBuilder = new StringBuilder(256);

        /// <summary>
        /// 玩家点击对话正文区域时触发。
        /// </summary>
        public event Action? AdvanceClicked;

        /// <summary>
        /// 玩家点击某个选项时触发，参数为选项在当前列表中的下标。
        /// </summary>
        public event Action<int>? OptionClicked;

        private void Awake()
        {
            contentButton.onClick.AddListener(HandleContentClicked);
            PrewarmOptionPool();
        }

        private void OnDestroy()
        {
            contentButton.onClick.RemoveListener(HandleContentClicked);
        }

        /// <summary>
        /// 显示一条台词文本，同时隐藏选项列表。说话人前缀与 TMP 颜色标签由 View 统一负责。
        /// </summary>
        public void ShowLine(string? speakerName, string? speakerColor, string text)
        {
            _textBuilder.Clear();

            if (!string.IsNullOrEmpty(speakerName))
            {
                string color = speakerColor ?? string.Empty;
                bool hasColor = color.Length > 0;

                if (hasColor)
                    _textBuilder.Append("<color=").Append(color).Append('>');

                _textBuilder.Append(speakerName);

                if (hasColor)
                    _textBuilder.Append("</color>");

                _textBuilder.Append('：');
            }

            _textBuilder.Append(text);
            lineText.SetText(_textBuilder);
        }

        /// <summary>
        /// 显示选项列表，同步消费传入的选项列表，不保存其引用。
        /// </summary>
        public void ShowChoices(IReadOnlyList<Line> options)
        {
            optionList.gameObject.SetActive(true);

            for (int i = 0; i < options.Count; i++)
            {
                int optionIndex = i;
                DialogueOption option = GetOption();
                option.Initialize(optionIndex, HandleOptionClicked);
                BuildOptionText(_textBuilder, options[i], optionIndex);
                option.SetText(_textBuilder);
                _optionInstances.Add(option);
            }
        }

        /// <summary>
        /// 隐藏选项列表，并把正在显示的选项实例归还到池中。
        /// </summary>
        public void HideChoices()
        {
            ReleaseOptionButtons();
            optionList.gameObject.SetActive(false);
        }

        private void HandleContentClicked()
        {
            AdvanceClicked?.Invoke();
        }

        private void HandleOptionClicked(int optionIndex)
        {
            OptionClicked?.Invoke(optionIndex);
        }

        // ================================================================================
        // 选项显示与对象池
        // ================================================================================

        /// <summary>
        /// 拼接选项编号和选项文本，编号从 1 开始。
        /// </summary>
        private static void BuildOptionText(StringBuilder builder, Line option, int index)
        {
            builder.Clear();
            AppendPositiveInt(builder, index + 1);
            builder.Append(". ");
            builder.Append(option.Text.Value);
        }

        /// <summary>
        /// 递归拼接正整数的每一位，避免 ToString 分配垃圾。
        /// </summary>
        private static void AppendPositiveInt(StringBuilder builder, int value)
        {
            if (value >= 10) AppendPositiveInt(builder, value / 10);
            builder.Append((char)('0' + value % 10));
        }

        /// <summary>
        /// 预热选项池。
        /// </summary>
        private void PrewarmOptionPool()
        {
            for (int i = 0; i < optionPoolPrewarmCount; i++)
            {
                DialogueOption option = CreateOption();
                _optionPool.Push(option);
            }
        }

        /// <summary>
        /// 创建一个新的 DialogueOption 实例，挂在 optionList 下，初始状态为隐藏。
        /// </summary>
        private DialogueOption CreateOption()
        {
            DialogueOption option = Instantiate(optionPrefab, optionList, false);
            option.gameObject.SetActive(false);
            return option;
        }

        /// <summary>
        /// 从选项池中获取一个 DialogueOption 实例，如果池为空则创建一个新的。
        /// </summary>
        private DialogueOption GetOption()
        {
            DialogueOption option = _optionPool.Count > 0
                ? _optionPool.Pop()
                : CreateOption();

            option.transform.SetAsLastSibling(); // 保证选项顺序与下标一致
            option.gameObject.SetActive(true);
            return option;
        }

        /// <summary>
        /// 释放所有选项按钮，将它们返回到选项池中。
        /// </summary>
        private void ReleaseOptionButtons()
        {
            for (int i = 0; i < _optionInstances.Count; i++)
            {
                DialogueOption option = _optionInstances[i];
                option.gameObject.SetActive(false);
                _optionPool.Push(option);
            }

            _optionInstances.Clear();
        }
    }
}
