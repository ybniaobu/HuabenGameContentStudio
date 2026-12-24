using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue.Json
{
    internal sealed class CharacterTypeJsonConverter : JsonConverter<CharacterType>
    {
        public override CharacterType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Span<byte> buffer = stackalloc byte[10]; // 最大长度为 10 的 "supporting"
            int length = reader.CopyString(buffer);
            return CharacterTypeExtensions.Parse(buffer.Slice(0, length));
        }
        
        public override void Write(Utf8JsonWriter writer, CharacterType value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToStorageValue());
        }
    }
}
