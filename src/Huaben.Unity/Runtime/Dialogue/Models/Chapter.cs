using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    public sealed class Chapter
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("title")]
        public LocalizedText Title { get; internal set; } = LocalizedText.Empty;
    }
}
