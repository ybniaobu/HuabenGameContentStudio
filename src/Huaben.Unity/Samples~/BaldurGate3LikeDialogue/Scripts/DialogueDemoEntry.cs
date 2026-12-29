using System.IO;
using UnityEngine;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 演示场景的组合根：创建演示用 SceneSelectModel、初始化 DialogueController、创建 UIService，
    /// 直接订阅 Model（DialogueRunner 的 EndScene、SceneSelectModel 的 SceneSelected）事件。
    /// </summary>
    [AddComponentMenu("Huaben/Dialogue Demo/Dialogue Demo Entry")]
    [DisallowMultipleComponent]
    public sealed class DialogueDemoEntry : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueController controller = null!;
        
        [SerializeField] private DialogueView dialogueView = null!;
        [SerializeField] private SceneSelectView sceneSelectView = null!;
        [SerializeField] private DialoguePresenter dialoguePresenter = null!;
        [SerializeField] private SceneSelectPresenter sceneSelectPresenter = null!;

        private UIService _uiService = null!;
        private DialogueRunner? _runner;
        private SceneSelectModel? _sceneSelectModel;

        private void Awake()
        {
            SceneSelectModel model = new SceneSelectModel();
            _sceneSelectModel = model;
            model.SceneSelected += HandleSceneSelected;
            
            controller.InitializeDatabase(model.CurrentChapterId, ResolveDialogueDirectory());
            _runner = controller.Dialogue!;
            _runner.EndScene += HandleSceneEnded;

            _uiService = new UIService();
            _uiService.Register(dialogueView);
            _uiService.Register(sceneSelectView);

            dialoguePresenter.Bind();
            sceneSelectPresenter.Bind(model);

            _uiService.Show<SceneSelectView>();
        }

        /// <summary>
        /// 示例的 Dialogue 数据目录与场景位于同一层。
        /// 编辑器下按当前场景的实际资产路径解析，因此导入到 Assets/Samples 任意位置后仍能加载；
        /// </summary>
        private string ResolveDialogueDirectory()
        {
            string scenePath = gameObject.scene.path;
            if (string.IsNullOrEmpty(scenePath))
                throw new DirectoryNotFoundException("Scene path is null or empty.");

            string projectDirectory = Path.GetDirectoryName(Application.dataPath)!;
            string? sceneDirectory = Path.GetDirectoryName(Path.Combine(projectDirectory, scenePath));
            if (string.IsNullOrEmpty(sceneDirectory))
                throw new DirectoryNotFoundException("Scene directory is null or empty.");

            string dialogueDirectory = Path.Combine(sceneDirectory, "Dialogue");
            
            if (!Directory.Exists(dialogueDirectory))
                throw new DirectoryNotFoundException($"Dialogue directory not found: {dialogueDirectory}");
            return dialogueDirectory;
        }

        private void OnDestroy()
        {
            if (_runner != null)
                _runner.EndScene -= HandleSceneEnded;

            if (_sceneSelectModel != null)
                _sceneSelectModel.SceneSelected -= HandleSceneSelected;

            dialoguePresenter.Unbind();
            sceneSelectPresenter.Unbind();
        }

        /// <summary>
        /// 场景选择 Model 发出 SceneSelected 后，切换到对应章节并启动该场景。
        /// </summary>
        private void HandleSceneSelected(string chapterId, string sceneId)
        {
            if (controller.Dialogue!.CurrentChapter.Id != chapterId)
            {
                if (!controller.TrySwitchChapter(chapterId))
                    return;
            }

            _uiService.Hide<SceneSelectView>();
            _uiService.Show<DialogueView>();
            controller.StartScene(sceneId);
        }

        /// <summary>
        /// 对话 Model（DialogueRunner）发出场景结束事件后，返回章节场景选择面板。
        /// </summary>
        private void HandleSceneEnded()
        {
            _uiService.Show<SceneSelectView>();
            _uiService.Hide<DialogueView>();
        }
    }
}
