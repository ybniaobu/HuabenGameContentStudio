using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// demo 的章节/场景选择按钮。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Selection Button")]
    public sealed class SelectionButton : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private TMP_Text? label;

        private Action? _clicked;
        private bool _selected;
        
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

            _clicked?.Invoke();
        }
        
        public void Subscribe(Action onClicked)
        {
            _clicked += onClicked;
        }

        public void SetLabel(string text)
        {
            label?.SetText(text);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Normal && _selected)
                base.DoStateTransition(SelectionState.Selected, instant);
            else
                base.DoStateTransition(state, instant);
        }
        
        public void SetSelected(bool selected)
        {
            _selected = selected;
            DoStateTransition(SelectionState.Normal, true);
        }
    }
}
