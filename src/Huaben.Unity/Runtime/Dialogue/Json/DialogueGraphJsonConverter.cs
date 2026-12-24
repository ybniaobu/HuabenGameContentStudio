using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue.Json
{
    /// <summary>
    /// 将 dialogue_{chapter.Id}.json 解析为 <see cref="DialogueGraph"/> 的自定义转换器。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 只负责读取烘焙产物，不做数据校验。JSON 结构、字段顺序、业务 ID 和引用完整性均由烘焙阶段保证，这里直接按既定格式解析。
    /// </para>
    /// <para>
    /// 依赖当前烘焙格式的约定：<c>lines</c> 按业务 ID 升序排列，其 JSON 顺序即节点下标；
    /// <c>line_links</c> 出现在 <c>lines</c> 之后，且也按按业务 ID 升序排列。
    /// 每个 <c>line_links</c> 的键按该顺序对应节点，中间缺失的节点视为无出边。
    /// </para>
    /// </remarks>
    internal sealed class DialogueGraphJsonConverter : JsonConverter<DialogueGraph>
    {
        private readonly Chapter _chapter;
        
        public DialogueGraphJsonConverter(Chapter chapter)
        {
            _chapter = chapter;
        }
        
        public override DialogueGraph Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Dictionary<string, Scene>? scenes = null;
            
            List<Line>? lines = null;
            Dictionary<string, int>? lineIndexById = null;
            List<int>? rowPtr = null;
            List<int>? colIdx = null;
            
            int currentRow = 0;

            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                if (reader.ValueTextEquals("scenes"))
                {
                    reader.Read(); // StartObject
                    scenes = ReadScenes(ref reader);
                }
                else if (reader.ValueTextEquals("lines"))
                {
                    reader.Read(); // StartObject
                    lines = ReadLines(ref reader);
                    
                    lineIndexById ??= new Dictionary<string, int>(lines.Count);
                    for (int i = 0; i < lines.Count; i++) lineIndexById.Add(lines[i].Id, i);

                    rowPtr ??= new List<int>(lines.Count + 1);
                    rowPtr.Add(0);
                }
                else if (reader.ValueTextEquals("line_links"))
                {
                    reader.Read(); // StartObject
                    colIdx = ReadLineLinks(ref reader, lines!, lineIndexById!, rowPtr!, ref currentRow);
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }

            CsrLineAdjacency adjacency = new CsrLineAdjacency(lines!.Count, rowPtr!, colIdx!);
            return new DialogueGraph(_chapter, lines, lineIndexById!, scenes!, adjacency);
        }

        private static Dictionary<string, Scene> ReadScenes(ref Utf8JsonReader reader)
        {
            Dictionary<string, Scene> scenes = new Dictionary<string, Scene>();
            
            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                string id = reader.GetString()!;
                reader.Read(); // StartObject

                Scene scene = JsonSerializer.Deserialize<Scene>(ref reader, DialogueJsonLoader.ItemOptions)!;
                scene.Id = id;
                scenes.Add(id, scene);
            }
            
            return scenes;
        }

        private static List<Line> ReadLines(ref Utf8JsonReader reader)
        {
            List<Line> lines = new List<Line>();
            
            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                string id = reader.GetString()!;
                reader.Read(); // StartObject

                Line line = JsonSerializer.Deserialize<Line>(ref reader, DialogueJsonLoader.ItemOptions)!;
                line.Id = id;
                lines.Add(line);
            }
            
            return lines;
        }

        private static List<int> ReadLineLinks(ref Utf8JsonReader reader, List<Line> lines, 
            Dictionary<string, int> lineIndexById, List<int> rowPtr, ref int currentRow)
        {
            List<int> colIdx = new List<int>();
            
            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;
                
                int fromIndex = currentRow;
                
                // 没匹配到的节点就是没有出边的 end 节点，依次补 rowPtr。
                // 可以这么做是因为烘焙阶段保证了 line_links 与 lines 按 Id 升序输出。
                while (!reader.ValueTextEquals(lines[fromIndex].Id))
                {
                    rowPtr.Add(colIdx.Count);
                    fromIndex++;
                }

                reader.Read(); // StartArray
                while (reader.Read()) // StartObject
                {
                    if (reader.TokenType == JsonTokenType.EndArray) break;

                    while (reader.Read()) // PropertyName
                    {
                        if (reader.TokenType == JsonTokenType.EndObject) break;

                        if (reader.ValueTextEquals("to_line"))
                        {
                            reader.Read();
                            string toLineId = reader.GetString()!; // TODO: Unity 7 后改用 CopyString(stackalloc char[]) + GetAlternateLookup<ReadOnlySpan<char>> 减少这次 gc 分配
                            colIdx.Add(lineIndexById[toLineId]);
                        }
                        else
                        {
                            reader.Read();
                            reader.Skip();
                        }
                    }
                }

                rowPtr.Add(colIdx.Count);
                currentRow = fromIndex + 1;
            }
            
            // 补齐没有出边的末尾节点
            while (currentRow < lines.Count)
            {
                rowPtr.Add(colIdx.Count);
                currentRow++;
            }
            
            return colIdx;
        }

        public override void Write(Utf8JsonWriter writer, DialogueGraph value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}