using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Scene
    {
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("entry_line")]
        public string EntryLineId { get; set; } = string.Empty;
    }
}
