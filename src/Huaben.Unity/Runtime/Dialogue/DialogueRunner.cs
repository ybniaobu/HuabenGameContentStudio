using System.IO;
using Huaben.Unity.Dialogue.Models;
using UnityEngine;

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// Unity 侧运行时入口：读取 StreamingAssets 下的 JSON 产物，
    /// 持有并驱动纯 C# 的 DialogueDatabase。
    /// </summary>
    public sealed class DialogueRunner : MonoBehaviour
    {
        [SerializeField] private string dialogueDirectory = "Dialogue";
        [SerializeField] private Locale locale = Locale.ZhCn;
        [SerializeField] private string chapterId = "ch01";
        [SerializeField] private string startSceneId = "ch01_s0001";
        [SerializeField] private bool startOnAwake = true;

        private string _resolvedDirectory;

        public DialogueDatabase Database { get; private set; }
        public string LastError { get; private set; }

        private void Awake()
        {
            InitializeDatabase();
        }

        /// <summary>
        /// 读取全局数据和初始章节并启动。可由 Awake 自动调用，也可以手动重试。
        /// </summary>
        public bool InitializeDatabase()
        {
            Database = null;
            LastError = null;
            _resolvedDirectory = ResolveDirectory();

            if (!DialogueJsonLoader.TryLoadGlobal(
                    _resolvedDirectory, locale, out DialogueGlobal global, out string error))
            {
                return Fail(error);
            }

            Locale fallbackLocale = global.Project.FallbackLocale;
            if (!DialogueJsonLoader.TryLoadChapter(
                    _resolvedDirectory, global, chapterId, locale, fallbackLocale,
                    out DialogueGraph graph, out error))
            {
                return Fail(error);
            }

            Database = new DialogueDatabase(global, graph, locale, fallbackLocale);

            if (startOnAwake &&
                !string.IsNullOrEmpty(startSceneId) &&
                !Database.TryStartScene(startSceneId))
            {
                return Fail("无法启动场景：" + startSceneId);
            }

            return true;
        }

        /// <summary>
        /// 加载并切换到另一章，保留同一个 DialogueDatabase 对象；成功后状态为 NotStarted。
        /// </summary>
        public bool TrySwitchChapter(string newChapterId)
        {
            if (Database == null)
                return Fail("DialogueDatabase 尚未初始化。");
            if (string.IsNullOrEmpty(newChapterId))
                return Fail("章节 ID 不能为空。");

            if (!DialogueJsonLoader.TryLoadChapter(
                    _resolvedDirectory, Database.Global, newChapterId,
                    Database.Locale, Database.FallbackLocale,
                    out DialogueGraph graph, out string error))
            {
                return Fail(error);
            }

            if (!Database.RebuildChapter(graph))
            {
                return Fail("无法重建章节：" + newChapterId);
            }

            LastError = null;
            return true;
        }

        public bool TryStartScene(string sceneId)
        {
            return Database != null && Database.TryStartScene(sceneId);
        }

        public bool Advance()
        {
            return Database != null && Database.Advance();
        }

        public bool Choose(int optionIndex)
        {
            return Database != null && Database.Choose(optionIndex);
        }

        private string ResolveDirectory()
        {
            if (string.IsNullOrEmpty(dialogueDirectory))
                return Application.streamingAssetsPath;
            if (Path.IsPathRooted(dialogueDirectory))
                return dialogueDirectory;

            return Path.Combine(Application.streamingAssetsPath, dialogueDirectory);
        }

        private bool Fail(string message)
        {
            LastError = message ?? "未知错误";
            Debug.LogError(LastError, this);
            return false;
        }
    }
}
