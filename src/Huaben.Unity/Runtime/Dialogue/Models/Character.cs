using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Character
    {
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("name")]
        public LocalizedText Name { get; set; } = LocalizedText.Empty;
        
        [JsonPropertyName("portrait")]
        public string Portrait { get; set; } = string.Empty;
        
        [JsonPropertyName("color")]
        public string Color { get; set; } = string.Empty;
        
        [JsonPropertyName("type")]
        public CharacterType Type { get; set; } = CharacterType.Npc;
    }
}
