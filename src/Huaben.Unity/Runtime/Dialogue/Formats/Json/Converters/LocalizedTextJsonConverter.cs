using System;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable

namespace Huaben.Unity.Dialogue.Json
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

            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                bool isDefault = reader.ValueTextEquals(_locale);
                bool isFallback = reader.ValueTextEquals(_fallbackLocale);
                
                reader.Read(); // String
                
                if (!isDefault && !isFallback) continue;
                
                if (reader.ValueTextEquals(string.Empty)) continue;
                
                if (isDefault) 
                    defaultText ??= reader.GetString();
                else if (isFallback && defaultText == null) // fallbackText 在 defaultText 前读取时会有一次多余的 string 分配
                    fallbackText ??= reader.GetString();
            }

            return new LocalizedText(defaultText ?? fallbackText ?? string.Empty);
        }
        
        public override void Write(Utf8JsonWriter writer, LocalizedText value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}
