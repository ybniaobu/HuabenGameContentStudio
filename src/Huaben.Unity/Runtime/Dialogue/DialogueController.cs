using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Huaben.Unity.Dialogue.Json;

#nullable enable

namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 对话系统 Unity 侧运行时入口。持有 DialogueRunner 并提供 MonoBehaviour 生命周期接口。
    /// 负责加载对话数据、切换章节、启动场景等操作。
    /// </summary>
    public sealed class DialogueController : MonoBehaviour
    {
        [SerializeField] private string dialogueDirectory = "Dialogue";
        [SerializeField] private Locale locale = Locale.ZhCn;
        [SerializeField] private Locale fallbackLocale = Locale.EnUs;
        [SerializeField] private DialogueRuntimeMode runtimeMode = DialogueRuntimeMode.Csr;
        [SerializeField] private string chapterId = "ch01";
        [SerializeField] private string startSceneId = "ch01_s0001";

        private string _resolvedDirectory = string.Empty;

        /// <summary>
        /// DialogueRunner 实例。可能为 null，表示尚未初始化或初始化失败。
        /// </summary>
        public DialogueRunner? Dialogue { get; private set; }

        private void Awake()
        {
            InitializeDatabase();
        }

        /// <summary>
        /// 读取全局数据和初始章节并启动。
        /// </summary>
        public void InitializeDatabase()
        {
            _resolvedDirectory = ResolveDirectory();
            
            DialogueJsonLoader.InitializeLocalization(locale, fallbackLocale);

            DialogueGlobal global = DialogueJsonLoader.LoadGlobal(_resolvedDirectory);
            DialogueGraph graph = DialogueJsonLoader.LoadChapter(_resolvedDirectory, global, chapterId, runtimeMode);
            
            Dialogue = new DialogueRunner(global, graph, locale, fallbackLocale);
            
            Dialogue.StartScene(startSceneId);
        }

        /// <summary>
        /// 加载并切换到另一章。失败时抛出异常。
        /// </summary>
        public void SwitchChapter(string newChapterId)
        {
            if (Dialogue == null) throw new InvalidOperationException("DialogueRunner 尚未初始化。");
            
            DialogueGraph graph = DialogueJsonLoader.LoadChapter(_resolvedDirectory, Dialogue.Global, newChapterId, runtimeMode);
            Dialogue.LoadNewChapter(graph);
        }
        
        /// <summary>
        /// 尝试加载并切换到另一章。返回 false 表示失败（例如章节不存在），不会抛异常。
        /// </summary>
        public bool TrySwitchChapter(string newChapterId)
        {
            if (Dialogue == null) return false;

            try
            {
                DialogueGraph graph = DialogueJsonLoader.LoadChapter(_resolvedDirectory, Dialogue.Global, newChapterId, runtimeMode);
                Dialogue.LoadNewChapter(graph);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"切换章节 {newChapterId} 失败：{e}");
                return false;
            }
        }

        /// <summary>
        /// 从指定场景的入口台词开始播放。
        /// </summary>
        /// <remarks>未初始化时无操作。</remarks>
        public void StartScene(string sceneId)
        {
            Dialogue?.StartScene(sceneId);
        }

        /// <summary>
        /// 推进对话，进入下一句台词。
        /// </summary>
        /// <remarks>未初始化时无操作。</remarks>
        public void Advance()
        {
            Dialogue?.Advance();
        }

        /// <summary>
        /// 选择对话选项并进入目标台词。
        /// </summary>
        /// <param name="optionIndex">选项索引。</param>
        /// <remarks>未初始化时无操作。</remarks>
        public void Choose(int optionIndex)
        {
            Dialogue?.Choose(optionIndex);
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
