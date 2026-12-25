using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    public sealed class Scene
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("entry_line")]
        public string EntryLineId { get; internal set; } = string.Empty;
    }
}
