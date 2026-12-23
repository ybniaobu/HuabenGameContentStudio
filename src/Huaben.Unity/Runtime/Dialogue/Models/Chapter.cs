using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Chapter
    {
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("title")]
        public LocalizedText Title { get; set; } = LocalizedText.Empty;
    }
}
