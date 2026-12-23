using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class LineFlowTypeJsonConverter : JsonConverter<LineFlowType>
    {
        public override LineFlowType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return LineFlowTypeExtensions.Parse(reader.ValueSpan);
        }
        
        public override void Write(Utf8JsonWriter writer, LineFlowType value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
