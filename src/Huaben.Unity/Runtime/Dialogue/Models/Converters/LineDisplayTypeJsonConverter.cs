using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class LineDisplayTypeJsonConverter : JsonConverter<LineDisplayType>
    {
        public override LineDisplayType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return LineDisplayTypeExtensions.Parse(reader.ValueSpan);
        }
        
        public override void Write(Utf8JsonWriter writer, LineDisplayType value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
