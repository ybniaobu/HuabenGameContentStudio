using System;
using System.Collections.Generic;

#nullable enable

namespace Huaben.Unity.Dialogue.Demo
{
    /// <summary>
    /// 管理所有 UI 面板，控制面板的显示、隐藏。
    /// </summary>
    public sealed class UIService
    {
        private readonly Dictionary<Type, UIView> _views = new Dictionary<Type, UIView>();

        /// <summary>
        /// 注册 UI 面板，重复注册会抛出异常。
        /// </summary>
        /// <param name="view"></param>
        /// <exception cref="InvalidOperationException"></exception>
        public void Register(UIView view)
        {
            Type type = view.GetType();
            if (_views.ContainsKey(type))
                throw new InvalidOperationException($"重复注册 UI 面板：{type.Name}");

            _views.Add(type, view);
        }

        /// <summary>
        /// 显示指定类型的 UI 面板，如果未注册则抛出异常。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public T Show<T>() where T : UIView
        {
            if (!_views.TryGetValue(typeof(T), out UIView? view))
                throw new InvalidOperationException($"未注册 UI 面板：{typeof(T).Name}");

            T typed = (T) view;
            typed.Show();
            return typed;
        }

        /// <summary>
        /// 隐藏指定类型的 UI 面板，如果未注册则抛出异常。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        public void Hide<T>() where T : UIView
        {
            if (!_views.TryGetValue(typeof(T), out UIView? view))
                throw new InvalidOperationException($"未注册 UI 面板：{typeof(T).Name}");
            
            T typed = (T) view;
            typed.Hide();
        }

        /// <summary>
        /// 隐藏所有已注册的 UI 面板。
        /// </summary>
        public void HideAll()
        {
            foreach (UIView view in _views.Values)
                view.Hide();
        }
    }
}
