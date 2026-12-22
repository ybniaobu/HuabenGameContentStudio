namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Project
    {
        public string Name { get; internal set; }
        public string Author { get; internal set; }
        public string Version { get; internal set; }
        public Locale DefaultLocale { get; internal set; }
        public Locale FallbackLocale { get; internal set; }
        public string OutputFormat { get; internal set; }
        public string RuntimeLayout { get; internal set; }
        public string BinaryLayout { get; internal set; }
    }
}
