using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Voices;

internal sealed record KittenVoice
{
    [JsonPropertyName("key")] public required string Key { get; init; }
}
