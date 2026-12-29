using UnityEngine;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// UI 面板基类，通过 CanvasGroup 控制显示、隐藏与输入接收。
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup? canvasGroup;

        public bool IsShowing { get; private set; }

        public virtual void Show()
        {
            canvasGroup!.alpha = 1f;
            canvasGroup!.interactable = true;
            canvasGroup!.blocksRaycasts = true;
            IsShowing = true;
        }

        public virtual void Hide()
        {
            canvasGroup!.alpha = 0f;
            canvasGroup!.interactable = false;
            canvasGroup!.blocksRaycasts = false;
            IsShowing = false;
        }
    }
}
