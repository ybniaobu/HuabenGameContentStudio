using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 对话选项组件。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Dialogue Option")]
    public sealed class DialogueOption : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private TMP_Text label = null!;

        private int _index;
        private Action<int>? _clicked;

        public void Initialize(int index, Action<int> onClicked)
        {
            _index = index;
            _clicked = onClicked;
        }

        public void SetText(StringBuilder builder)
        {
            label.SetText(builder);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;

            InvokeClicked();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            InvokeClicked();
        }

        private void InvokeClicked()
        {
            if (!IsActive() || !IsInteractable()) return;
            _clicked?.Invoke(_index);
        }
    }
}
