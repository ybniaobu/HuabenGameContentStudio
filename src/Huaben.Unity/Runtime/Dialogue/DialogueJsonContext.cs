using System.Text.Json.Serialization;
using Huaben.Unity.Dialogue.Models;

namespace Huaben.Unity.Dialogue
{
    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(DialogueGlobal))]
    [JsonSerializable(typeof(Project))]
    [JsonSerializable(typeof(Character))]
    [JsonSerializable(typeof(Chapter))]
    [JsonSerializable(typeof(Line))]
    [JsonSerializable(typeof(Scene))]
    internal partial class DialogueJsonContext : JsonSerializerContext
    {
        
    }
}