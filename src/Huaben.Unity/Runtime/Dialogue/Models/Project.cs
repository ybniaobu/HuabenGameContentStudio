using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Project
    {
        [JsonPropertyName("name")] 
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("author")]
        public string Author { get; set; } = string.Empty;
        
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;
        
        [JsonPropertyName("default_locale")]
        public Locale DefaultLocale { get; set; } = Locale.ZhCn;
        
        [JsonPropertyName("fallback_locale")]
        public Locale FallbackLocale { get; set; } = Locale.EnUs;
        
        [JsonPropertyName("output_format")]
        public string OutputFormat { get; set; } = string.Empty;
        
        [JsonPropertyName("runtime_layout")]
        public string RuntimeLayout { get; set; } = string.Empty;
        
        [JsonPropertyName("binary_layout")]
        public string BinaryLayout { get; set; } = string.Empty;
    }
}
