using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue.Json
{
    internal sealed class LineDisplayTypeJsonConverter : JsonConverter<LineDisplayType>
    {
        public override LineDisplayType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Span<byte> buffer = stackalloc byte[6]; // 最大长度为 6 的 "common" 或 "option"
            int length = reader.CopyString(buffer);
            return LineDisplayTypeExtensions.Parse(buffer.Slice(0, length));
        }
        
        public override void Write(Utf8JsonWriter writer, LineDisplayType value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
