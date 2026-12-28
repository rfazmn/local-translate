using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Voices;

internal sealed record KittenLanguage
{
    [JsonPropertyName("model_file")] public required string ModelFile { get; init; }
    [JsonPropertyName("voices")] public required string VoicesFile { get; init; }
}
