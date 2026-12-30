namespace Huaben.Unity.Dialogue
{
    /// <summary>
    /// 一段已经按运行时语言解析完成的本地化文本。
    /// </summary>
    /// <remarks>
    /// 反序列化时会根据当前运行时语言和回退语言选择合适的文本。
    /// </remarks>
    public readonly struct LocalizedText // TODO: 7.0 后更新为 readonly record struct
    {
        /// <summary>
        /// 本地化文本的值。可能为空字符串，但不会为 null。
        /// 为空字符串表示该文本在当前语言和回退语言下都没有对应的文本。
        /// </summary>
        public string Value { get; }
        
        public LocalizedText(string value) => Value = value;
        
        /// <summary>
        /// 表示空文本的实例，值等于 <see cref="string.Empty"/>。
        /// </summary>
        public static LocalizedText Empty { get; } = new (string.Empty);
    }
}