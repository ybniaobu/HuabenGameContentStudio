using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    public sealed class Line
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("character_id")]
        public string CharacterId { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("display_type")] 
        public LineDisplayType DisplayType { get; internal set; } = LineDisplayType.Common;
        
        [JsonInclude]
        [JsonPropertyName("flow_type")]
        public LineFlowType FlowType { get; internal set; } = LineFlowType.Next;
        
        [JsonInclude]
        [JsonPropertyName("once")]
        public bool Once { get; internal set; }
        
        [JsonInclude]
        [JsonPropertyName("visible_if")]
        public string VisibleIf { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("enabled_if")]
        public string EnabledIf { get; internal set; } = string.Empty;
        
        [JsonInclude]
        [JsonPropertyName("texts")]
        public LocalizedText Text { get; internal set; } = LocalizedText.Empty;
    }
}
