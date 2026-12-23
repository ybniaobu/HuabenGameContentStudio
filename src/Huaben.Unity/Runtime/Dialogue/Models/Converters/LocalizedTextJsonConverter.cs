using System;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class LocalizedTextJsonConverter : JsonConverter<LocalizedText>
    {
        private readonly string _locale;
        private readonly string _fallbackLocale;
        
        public LocalizedTextJsonConverter(Locale locale, Locale fallbackLocale)
        {
            _locale = locale.ToStorageValue();
            _fallbackLocale = fallbackLocale.ToStorageValue();
        }
        
        public override LocalizedText Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject) 
                throw new JsonException("texts 必须是对象。");
            
            string? defaultText = null;
            string? fallbackText = null;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    throw new JsonException("texts 的属性名必须是 locale。");

                bool isDefault = reader.ValueTextEquals(_locale.AsSpan());
                bool isFallback = reader.ValueTextEquals(_fallbackLocale.AsSpan());
                
                reader.Read();
                
                if (reader.TokenType == JsonTokenType.Null) continue;
                if (reader.ValueTextEquals(string.Empty)) continue;
                
                string? text = reader.GetString();
                
                if (isDefault) defaultText ??= text;
                else if (isFallback) fallbackText ??= text;
            }

            return new LocalizedText(defaultText ?? fallbackText ?? string.Empty);
        }
        
        public override void Write(Utf8JsonWriter writer, LocalizedText value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}
