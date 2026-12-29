using UnityEngine;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 章节场景选择面板的 Presenter。
    /// View 的点击事件由 Presenter 转交 Model，Presenter 再把 Model 的当前业务变化同步到 View。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Scene Select Presenter")]
    [DisallowMultipleComponent]
    public sealed class SceneSelectPresenter : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private SceneSelectView view = null!;

        private SceneSelectModel _model = null!;

        /// <summary>
        /// 订阅 View 事件并同步 Model 的初始选择状态。
        /// </summary>
        public void Bind(SceneSelectModel model)
        {
            _model = model;
            view.ChapterClicked += HandleChapterClicked;
            view.SceneClicked += HandleSceneClicked;
            SyncSelection();
        }

        /// <summary>
        /// 取消 View 事件订阅。
        /// </summary>
        public void Unbind()
        {
            view.ChapterClicked -= HandleChapterClicked;
            view.SceneClicked -= HandleSceneClicked;
        }

        private void HandleChapterClicked(int chapterIndex)
        {
            _model.SelectChapter(chapterIndex);
            SyncSelection();
        }

        private void HandleSceneClicked(int sceneIndex)
        {
            _model.SelectScene(sceneIndex);
            SyncSelection();
        }

        private void SyncSelection()
        {
            view.SelectChapter(_model.CurrentChapterIndex);
            view.SelectScene(_model.CurrentSceneIndex);
        }
    }
}
