using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Huaben.Unity.Editor
{
    /// <summary>
    /// UI Toolkit 扩展方法。
    /// </summary>
    internal static class UtkEditorExtensions
    {
        /// <summary>
        /// 获取指定名称的元素，若不存在则抛异常。
        /// </summary>
        public static T Require<T>(this VisualElement root, string elementName) where T : VisualElement
        {
            var element = root.Q<T>(elementName);
            if (element == null)
                throw new System.InvalidOperationException($"[UtkEditorExtensions] UXML 里缺少元素：{elementName}");
            return element;
        }
    }
}