using System;
using UnityEngine;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 章节场景选择面板 View，挂在 SceneSelectPanel 上。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Scene Select View")]
    [DisallowMultipleComponent]
    public sealed class SceneSelectView : UIView
    {
        [Header("References")]
        [SerializeField] private SelectionButton[] chapterButtons = null!;
        [SerializeField] private SelectionButton[] sceneButtons = null!;

        /// <summary>
        /// 当前界面上显示为选中的章节下标，-1 表示尚未同步选中态。仅用于更新按钮外观。
        /// </summary>
        public int CurrentSelectChapter { get; private set; } = -1;

        /// <summary>
        /// 当前界面上显示为选中的场景下标，-1 表示尚未同步选中态。仅用于更新按钮外观。
        /// </summary>
        public int CurrentSelectScene { get; private set; } = -1;

        /// <summary>
        /// 点击章节按钮时触发，参数为章节按钮下标。
        /// </summary>
        public event Action<int>? ChapterClicked;

        /// <summary>
        /// 点击场景按钮时触发，参数为场景按钮下标。
        /// </summary>
        public event Action<int>? SceneClicked;

        private void Awake()
        {
            for (int i = 0; i < chapterButtons.Length; i++)
            {
                int index = i;
                chapterButtons[i].Subscribe(() => ChapterClicked?.Invoke(index));
            }

            for (int i = 0; i < sceneButtons.Length; i++)
            {
                int index = i;
                sceneButtons[i].Subscribe(() => SceneClicked?.Invoke(index));
            }
        }

        /// <summary>
        /// 设置当前选中的章节按钮外观。
        /// </summary>
        public void SelectChapter(int selectedIndex)
        {
            if (CurrentSelectChapter == selectedIndex)
                return;

            if (CurrentSelectChapter >= 0)
                chapterButtons[CurrentSelectChapter].SetSelected(false);

            CurrentSelectChapter = selectedIndex;
            chapterButtons[selectedIndex].SetSelected(true);
        }

        /// <summary>
        /// 设置当前选中的场景按钮外观。
        /// </summary>
        public void SelectScene(int selectedIndex)
        {
            if (CurrentSelectScene == selectedIndex)
                return;

            if (CurrentSelectScene >= 0)
                sceneButtons[CurrentSelectScene].SetSelected(false);

            CurrentSelectScene = selectedIndex;
            sceneButtons[selectedIndex].SetSelected(true);
        }
    }
}
