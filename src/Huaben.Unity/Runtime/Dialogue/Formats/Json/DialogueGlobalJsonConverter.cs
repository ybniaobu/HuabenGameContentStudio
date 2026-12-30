using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue.Json
{
    /// <summary>
    /// 将 <c>dialogue_global.json</c> 解析为 <see cref="DialogueGlobal"/> 的自定义转换器。
    /// </summary>
    /// <remarks>
    /// 只负责读取烘焙产物，不做数据校验。JSON 的结构、字段顺序和业务 ID 均由烘焙阶段保证，这里直接按既定格式解析。
    /// </remarks>
    internal sealed class DialogueGlobalJsonConverter : JsonConverter<DialogueGlobal>
    {
        public override DialogueGlobal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Project? project = null;
            Dictionary<string, Chapter>? chapters = null;
            Dictionary<string, Character>? characters = null;

            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                if (reader.ValueTextEquals("project"))
                {
                    reader.Read(); // StartObject
                    project = JsonSerializer.Deserialize<Project>(ref reader, DialogueJsonLoader.ItemOptions);
                }
                else if (reader.ValueTextEquals("chapters"))
                {
                    reader.Read(); // StartArray
                    chapters = ReadChapters(ref reader);
                }
                else if (reader.ValueTextEquals("characters"))
                {
                    reader.Read(); // StartArray
                    characters = ReadCharacters(ref reader);
                }
                else
                {
                    reader.Read(); // Skip the value of the unknown property
                    reader.Skip();
                }
            }

            DialogueGlobal result = new DialogueGlobal
            {
                Project = project!,
                Chapters = chapters!,
                Characters = characters!
            };

            return result;
        }
        
        private static Dictionary<string, Chapter> ReadChapters(ref Utf8JsonReader reader)
        {
            Dictionary<string, Chapter> chapters = new Dictionary<string, Chapter>();

            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;
                
                Chapter chapter = JsonSerializer.Deserialize<Chapter>(ref reader, DialogueJsonLoader.ItemOptions)!;
                chapters.Add(chapter.Id, chapter);
            }

            return chapters;
        }

        private static Dictionary<string, Character> ReadCharacters(ref Utf8JsonReader reader)
        {
            Dictionary<string, Character> characters = new Dictionary<string, Character>();

            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;

                Character character = JsonSerializer.Deserialize<Character>(ref reader, DialogueJsonLoader.ItemOptions)!;
                characters.Add(character.Id, character);
            }

            return characters;
        }

        public override void Write(Utf8JsonWriter writer, DialogueGlobal value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}