using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class Line
    {
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("character_id")]
        public string CharacterId { get; set; } = string.Empty;
        
        [JsonPropertyName("display_type")] 
        public LineDisplayType DisplayType { get; set; } = LineDisplayType.Common;
        
        [JsonPropertyName("flow_type")]
        public LineFlowType FlowType { get; set; } = LineFlowType.Next;
        
        [JsonPropertyName("once")]
        public bool Once { get; set; }
        
        [JsonPropertyName("visible_if")]
        public string VisibleIf { get; set; } = string.Empty;
        
        [JsonPropertyName("enabled_if")]
        public string EnabledIf { get; set; } = string.Empty;
        
        [JsonPropertyName("texts")]
        public LocalizedText Text { get; set; } = LocalizedText.Empty;
    }
}
