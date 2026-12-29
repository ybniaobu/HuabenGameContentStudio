using System;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 场景选择面板的 Model：持有章节/场景目录、当前选择状态，并发出场景选择事件。
    /// </summary>
    public sealed class SceneSelectModel
    {
        private static readonly string[] ChapterIds = { "ch01", "ch02" };
        private static readonly string[][] SceneIds =
        {
            new[]
            {
                "ch01_s0001", "ch01_s0002", "ch01_s0003", "ch01_s0004",
                "ch01_s0005", "ch01_s0006", "ch01_s0007", "ch01_s0008",
                "ch01_s0009", "ch01_s0010", "ch01_s0011", "ch01_s0012",
            },
            new[]
            {
                "ch02_s0001", "ch02_s0002", "ch02_s0003", "ch02_s0004",
                "ch02_s0005", "ch02_s0006", "ch02_s0007", "ch02_s0008",
                "ch02_s0009", "ch02_s0010", "ch02_s0011", "ch02_s0012",
            },
        };

        public int CurrentChapterIndex { get; private set; }

        public int CurrentSceneIndex { get; private set; }

        public string CurrentChapterId => ChapterIds[CurrentChapterIndex];

        public string CurrentSceneId => SceneIds[CurrentChapterIndex][CurrentSceneIndex];

        /// <summary>
        /// 选定场景后触发，参数为章节业务 ID 和场景业务 ID。
        /// </summary>
        public event Action<string, string>? SceneSelected;

        /// <summary>
        /// 选中章节，并默认选中该章的场景一。
        /// </summary>
        public void SelectChapter(int chapterIndex)
        {
            CurrentChapterIndex = chapterIndex;
            CurrentSceneIndex = 0;
        }

        /// <summary>
        /// 选择场景并通知订阅方。
        /// </summary>
        public void SelectScene(int sceneIndex)
        {
            CurrentSceneIndex = sceneIndex;
            SceneSelected?.Invoke(CurrentChapterId, CurrentSceneId);
        }
    }
}
