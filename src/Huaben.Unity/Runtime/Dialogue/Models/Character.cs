using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    public sealed class Character
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("name")]
        public LocalizedText Name { get; internal set; } = LocalizedText.Empty;
        
        [JsonInclude]
        [JsonPropertyName("portrait")]
        public string Portrait { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("color")]
        public string Color { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("type")]
        public CharacterType Type { get; internal set; } = CharacterType.Npc;
    }
}
