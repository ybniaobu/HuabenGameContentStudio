using System.IO;
using UnityEngine;
using Huaben.Unity.Dialogue.Models;

#nullable enable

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
        [SerializeField] private Locale fallbackLocale = Locale.EnUs;
        [SerializeField] private string chapterId = "ch01";
        [SerializeField] private string startSceneId = "ch01_s0001";

        private string _resolvedDirectory;

        public DialogueDatabase? Database { get; private set; }

        private void Awake()
        {
            InitializeDatabase();
        }

        /// <summary>
        /// 读取全局数据和初始章节并启动。可由 Awake 自动调用，也可以手动重试。
        /// </summary>
        public bool InitializeDatabase()
        {
            _resolvedDirectory = ResolveDirectory();

            DialogueGlobal global = DialogueJsonLoader.LoadGlobal(_resolvedDirectory, locale, fallbackLocale);
            
            DialogueJsonLoader.TryLoadChapter(_resolvedDirectory, global, chapterId, locale, fallbackLocale,
                    out DialogueGraph graph);


            Database = new DialogueDatabase(global, graph, locale, fallbackLocale);
            Database.StartScene(startSceneId);
            return true;
        }

        /// <summary>
        /// 加载并切换到另一章，保留同一个 DialogueDatabase 对象；成功后状态为 NotStarted。
        /// </summary>
        public bool TrySwitchChapter(string newChapterId)
        {
            if (Database == null) return false;
            
            DialogueJsonLoader.TryLoadChapter(
                _resolvedDirectory, Database.Global, newChapterId,
                Database.Locale, Database.FallbackLocale,
                out DialogueGraph graph);

            Database.RebuildChapter(graph);
            
            return true;
        }

        public void StartScene(string sceneId)
        {
            Database?.StartScene(sceneId);
        }

        public bool Advance()
        {
            return Database?.Advance() ?? false;
        }

        public bool Choose(int optionIndex)
        {
            return Database?.Choose(optionIndex) ?? false;
        }

        private string ResolveDirectory()
        {
            if (string.IsNullOrEmpty(dialogueDirectory))
                return Application.streamingAssetsPath;
            if (Path.IsPathRooted(dialogueDirectory))
                return dialogueDirectory;

            return Path.Combine(Application.streamingAssetsPath, dialogueDirectory);
        }
    }
}
