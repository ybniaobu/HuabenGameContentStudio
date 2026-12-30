using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    public sealed class Project
    {
        [JsonInclude]
        [JsonPropertyName("name")] 
        public string Name { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("author")]
        public string Author { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("version")]
        public string Version { get; internal set; } = string.Empty;
    }
}
