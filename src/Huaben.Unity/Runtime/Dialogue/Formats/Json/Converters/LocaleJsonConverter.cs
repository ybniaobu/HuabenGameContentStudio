using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Huaben.Unity.Dialogue.Json
{
    internal sealed class LocaleJsonConverter : JsonConverter<Locale>
    {
        public override Locale Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Span<byte> buffer = stackalloc byte[5]; // 长度都为 5
            int length = reader.CopyString(buffer);
            return LocaleExtensions.Parse(buffer.Slice(0, length));
        }
        
        public override void Write(Utf8JsonWriter writer, Locale value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
