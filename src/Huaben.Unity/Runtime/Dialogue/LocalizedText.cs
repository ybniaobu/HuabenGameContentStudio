namespace Huaben.Unity.Dialogue
{
    internal readonly struct LocalizedText // TODO: 7.0 后更新为 readonly record struct
    {
        public string Value { get; }
        
        public LocalizedText(string value) => Value = value;
        
        public static LocalizedText Empty { get; } = new (string.Empty);
    }
}