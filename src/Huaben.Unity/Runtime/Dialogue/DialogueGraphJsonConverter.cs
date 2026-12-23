using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue.Models
{
    internal sealed class DialogueGraphJsonConverter : JsonConverter<DialogueGraph>
    {
        private readonly Chapter _chapter;
        private readonly JsonSerializerOptions _itemOptions;
        
        public DialogueGraphJsonConverter(Chapter chapter, JsonSerializerOptions itemOptions)
        {
            _chapter = chapter;
            _itemOptions = itemOptions;
        }
        
        public override DialogueGraph Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException("章节文件顶层必须是对象。");

            List<Line> lines = new List<Line>();
            Dictionary<string, Scene> scenes =
                new Dictionary<string, Scene>(StringComparer.Ordinal);

            Dictionary<string, int> lineIndexById = null!;

            List<int> rowPtr = new List<int>();
            List<int> colIdx = new List<int>();
            int currentRow = 0;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    continue;

                if (reader.ValueTextEquals("scenes"))
                {
                    reader.Read();
                    ReadScenes(ref reader, scenes, _itemOptions);
                }
                else if (reader.ValueTextEquals("lines"))
                {
                    reader.Read();
                    ReadLines(ref reader, lines, _itemOptions);

                    // lines 已由烘焙器按 Id 升序输出，顺序即节点下标
                    lineIndexById = new Dictionary<string, int>(
                        lines.Count, StringComparer.Ordinal);

                    for (int i = 0; i < lines.Count; i++)
                        lineIndexById.Add(lines[i].Id, i);

                    rowPtr.Clear();
                    rowPtr.Add(0);
                    currentRow = 0;
                }
                else if (reader.ValueTextEquals("line_links"))
                {
                    reader.Read();
                    ReadLineLinks(
                        ref reader,
                        lineIndexById,
                        rowPtr,
                        colIdx,
                        ref currentRow);
                }
                else
                {
                    reader.Read();
                    SkipValue(ref reader);
                }
            }

            // 补齐没有出边的末尾节点
            while (currentRow < lines.Count)
            {
                rowPtr.Add(colIdx.Count);
                currentRow++;
            }

            CsrLineAdjacency adjacency =
                new CsrLineAdjacency(lines.Count, rowPtr, colIdx);

            return new DialogueGraph(
                _chapter,
                lines.ToArray(),
                lineIndexById,
                scenes,
                adjacency);
        }

        private static void ReadScenes(
            ref Utf8JsonReader reader,
            Dictionary<string, Scene> scenes,
            JsonSerializerOptions options)
        {
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    continue;

                string id = reader.GetString()!;
                reader.Read();

                Scene scene = JsonSerializer.Deserialize<Scene>(ref reader, options)!;
                scene.Id = id;
                scenes.Add(id, scene);
            }
        }

        private static void ReadLines(
            ref Utf8JsonReader reader,
            List<Line> lines,
            JsonSerializerOptions options)
        {
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    continue;

                string id = reader.GetString()!;
                reader.Read();

                Line line = JsonSerializer.Deserialize<Line>(ref reader, options)!;
                line.Id = id;
                lines.Add(line);
            }
        }

        private static void ReadLineLinks(
            ref Utf8JsonReader reader,
            Dictionary<string, int> lineIndexById,
            List<int> rowPtr,
            List<int> colIdx,
            ref int currentRow)
        {
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    continue;

                string fromLineId = reader.GetString()!;
                int fromIndex = lineIndexById[fromLineId];

                // 补齐中间没有出边的节点
                while (currentRow < fromIndex)
                {
                    rowPtr.Add(colIdx.Count);
                    currentRow++;
                }

                reader.Read(); // StartArray

                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.EndArray)
                        break;

                    if (reader.TokenType != JsonTokenType.StartObject)
                        throw new JsonException("出边必须是对象。");

                    while (reader.Read())
                    {
                        if (reader.TokenType == JsonTokenType.EndObject)
                            break;

                        if (reader.TokenType != JsonTokenType.PropertyName)
                            continue;

                        if (reader.ValueTextEquals("to_line"))
                        {
                            reader.Read();
                            string toLineId = reader.GetString()!;
                            colIdx.Add(lineIndexById[toLineId]);
                        }
                        else
                        {
                            reader.Read();
                            SkipValue(ref reader);
                        }
                    }
                }

                rowPtr.Add(colIdx.Count);
                currentRow = fromIndex + 1;
            }
        }

        private static void SkipValue(ref Utf8JsonReader reader)
        {
            if (reader.TokenType != JsonTokenType.StartObject &&
                reader.TokenType != JsonTokenType.StartArray)
            {
                return;
            }

            int depth = 1;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.StartObject ||
                    reader.TokenType == JsonTokenType.StartArray)
                {
                    depth++;
                }
                else if (reader.TokenType == JsonTokenType.EndObject ||
                         reader.TokenType == JsonTokenType.EndArray)
                {
                    depth--;
                    if (depth == 0)
                        return;
                }
            }
        }

        public override void Write(
            Utf8JsonWriter writer,
            DialogueGraph value,
            JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}