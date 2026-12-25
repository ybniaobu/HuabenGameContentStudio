using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

#nullable enable

namespace Huaben.Unity.Dialogue.Json
{
    /// <summary>
    /// 将 <c>dialogue_{chapter.Id}.json</c> 解析为 <see cref="DialogueGraph"/> 的自定义转换器，
    /// 并构建 CSR 邻接结构。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 只负责读取烘焙产物，不做数据校验。JSON 结构、字段顺序、业务 ID 和引用完整性均由烘焙阶段保证，这里直接按既定格式解析。
    /// </para>
    /// <para>
    /// 依赖当前烘焙格式的约定：<c>lines</c> 按业务 ID 升序排列，其 JSON 顺序即对话图节点下标；
    /// <c>line_links</c> 按 <c>from_line</c> 的业务 ID 升序排列，
    /// 每个 <c>line_links</c> 按该顺序对应对话图节点，中间缺失的节点视为无出边。
    /// </para>
    /// </remarks>
    internal sealed class CsrDialogueGraphJsonConverter : JsonConverter<DialogueGraph>
    {
        private readonly Chapter _chapter;
        
        public CsrDialogueGraphJsonConverter(Chapter chapter)
        {
            _chapter = chapter;
        }
        
        public override DialogueGraph Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Dictionary<string, Scene>? scenes = null;
            
            List<Line>? lines = null;
            Dictionary<string, int>? lineIndexById = null;
            int[]? rowPtr = null;
            List<int>? colIdx = null;
            
            int currentRow = 0;

            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                if (reader.ValueTextEquals("scenes"))
                {
                    reader.Read(); // StartArray
                    scenes = DialogueGraphJsonReadHelper.ReadScenes(ref reader);
                }
                else if (reader.ValueTextEquals("lines"))
                {
                    reader.Read(); // StartArray
                    lines = DialogueGraphJsonReadHelper.ReadLines(ref reader);
                    lineIndexById = DialogueGraphJsonReadHelper.BuildLineIndex(lines);

                    rowPtr ??= new int[lines.Count + 1];
                    rowPtr[0] = 0;
                }
                else if (reader.ValueTextEquals("line_links"))
                {
                    reader.Read(); // StartArray
                    colIdx = ReadLineLinks(ref reader, lines!, lineIndexById!, rowPtr!, ref currentRow);
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }

            CsrLineAdjacency adjacency = new CsrLineAdjacency(rowPtr!, colIdx!);
            return new DialogueGraph(_chapter, lines!, lineIndexById!, scenes!, adjacency);
        }
        
        private static List<int> ReadLineLinks(ref Utf8JsonReader reader, List<Line> lines, 
            Dictionary<string, int> lineIndexById, int[] rowPtr, ref int currentRow)
        {
            List<int> colIdx = new List<int>();
            
            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;
                
                reader.Read(); // PropertyName "from_line"
                reader.Read(); // string "from_line"
                
                // 没匹配到的节点就是没有出边的 end 节点，依次补 rowPtr。
                // 可以这么做是因为烘焙阶段保证了 line_links 与 lines 按 Id 升序输出。
                int fromIndex = currentRow;
                while (!reader.ValueTextEquals(lines[fromIndex].Id))
                {
                    rowPtr[fromIndex + 1] = colIdx.Count;
                    fromIndex++;
                }
                
                reader.Read(); // PropertyName "to_lines"
                reader.Read(); // StartArray
                
                while (reader.Read()) // string "to_line"
                {
                    if (reader.TokenType == JsonTokenType.EndArray) break;
                    
                    string toLineId = reader.GetString()!; // TODO: Unity 7 后改用 CopyString(stackalloc char[]) + GetAlternateLookup<ReadOnlySpan<char>> 减少这次 gc 分配
                    colIdx.Add(lineIndexById[toLineId]);
                }
                
                reader.Read(); // EndObject

                rowPtr[fromIndex + 1] = colIdx.Count;
                currentRow = fromIndex + 1;
            }
            
            // 补齐没有出边的末尾节点
            while (currentRow < lines.Count)
            {
                rowPtr[currentRow + 1] = colIdx.Count;
                currentRow++;
            }
            
            return colIdx;
        }

        public override void Write(Utf8JsonWriter writer, DialogueGraph value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
    
    /// <summary>
    /// 将 <c>dialogue_{chapter.Id}.json</c> 解析为 <see cref="DialogueGraph"/> 的自定义转换器，
    /// 并构建按节点下标索引的邻接表。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 只负责读取烘焙产物，不做数据校验。JSON 结构、字段顺序、业务 ID 和引用完整性均由烘焙阶段保证，这里直接按既定格式解析。
    /// 排序约定同 <see cref="CsrDialogueGraphJsonConverter"/>。
    /// </para>
    /// <para>
    /// 与 CSR 版本不同，这里不构建 <c>rowPtr</c> 和连续边表，
    /// 而是先为每个节点准备一个空 List，再按 <c>line_links</c>
    /// 顺序直接填入目标节点下标。
    /// </para>
    /// </remarks>
    internal sealed class ListDialogueGraphJsonConverter : JsonConverter<DialogueGraph>
    {
        private readonly Chapter _chapter;

        public ListDialogueGraphJsonConverter(Chapter chapter)
        {
            _chapter = chapter;
        }
        
        public override DialogueGraph Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Dictionary<string, Scene>? scenes = null;
            List<Line>? lines = null;
            Dictionary<string, int>? lineIndexById = null;
            List<int>[]? outgoing = null;
            
            int currentRow = 0;

            while (reader.Read()) // PropertyName
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;

                if (reader.ValueTextEquals("scenes"))
                {
                    reader.Read(); // StartArray
                    scenes = DialogueGraphJsonReadHelper.ReadScenes(ref reader);
                }
                else if (reader.ValueTextEquals("lines"))
                {
                    reader.Read(); // StartArray
                    lines = DialogueGraphJsonReadHelper.ReadLines(ref reader);
                    lineIndexById = DialogueGraphJsonReadHelper.BuildLineIndex(lines);

                    outgoing = new List<int>[lines.Count];
                    for (int i = 0; i < outgoing.Length; i++)
                        outgoing[i] = new List<int>();
                }
                else if (reader.ValueTextEquals("line_links"))
                {
                    reader.Read(); // StartArray
                    ReadLineLinks(ref reader, lines!, lineIndexById!, outgoing!, ref currentRow);
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }

            return new DialogueGraph(
                _chapter,
                lines!,
                lineIndexById!,
                scenes!,
                new ListLineAdjacency(outgoing!));
        }
        
        private static void ReadLineLinks(ref Utf8JsonReader reader, List<Line> lines,
            Dictionary<string, int> lineIndexById, List<int>[] outgoing, ref int currentRow)
        {
            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                    break;

                reader.Read(); // PropertyName "from_line"
                reader.Read(); // string "from_line"

                int fromIndex = currentRow;
                while (!reader.ValueTextEquals(lines[fromIndex].Id))
                    fromIndex++;

                reader.Read(); // PropertyName "to_lines"
                reader.Read(); // StartArray

                while (reader.Read()) // string "to_line"
                {
                    if (reader.TokenType == JsonTokenType.EndArray)
                        break;

                    string toLineId = reader.GetString()!;
                    outgoing[fromIndex].Add(lineIndexById[toLineId]);
                }

                reader.Read(); // EndObject
                currentRow = fromIndex + 1;
            }
        }
        
        public override void Write(Utf8JsonWriter writer, DialogueGraph value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
    
    internal static class DialogueGraphJsonReadHelper
    {
        public static Dictionary<string, Scene> ReadScenes(ref Utf8JsonReader reader)
        {
            Dictionary<string, Scene> scenes = new Dictionary<string, Scene>();
            
            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;

                Scene scene = JsonSerializer.Deserialize<Scene>(ref reader, DialogueJsonLoader.ItemOptions)!;
                scenes.Add(scene.Id, scene);
            }
            
            return scenes;
        }

        public static List<Line> ReadLines(ref Utf8JsonReader reader)
        {
            List<Line> lines = new List<Line>();
            
            while (reader.Read()) // StartObject
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;

                Line line = JsonSerializer.Deserialize<Line>(ref reader, DialogueJsonLoader.ItemOptions)!;
                lines.Add(line);
            }
            
            return lines;
        }
        
        public static Dictionary<string, int> BuildLineIndex(List<Line> lines)
        {
            Dictionary<string, int> lineIndexById = new Dictionary<string, int>(lines.Count);
            
            for (int i = 0; i < lines.Count; i++)
                lineIndexById.Add(lines[i].Id, i);
            
            return lineIndexById;
        }
    }
}