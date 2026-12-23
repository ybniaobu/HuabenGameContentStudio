using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Huaben.Unity
{
    internal sealed class LocaleJsonConverter : JsonConverter<Locale>
    {
        public override Locale Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return LocaleExtensions.Parse(reader.ValueSpan);
        }
        
        public override void Write(Utf8JsonWriter writer, Locale value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
