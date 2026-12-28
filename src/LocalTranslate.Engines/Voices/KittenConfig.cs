using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Voices;

internal sealed record KittenConfig
{
    [JsonPropertyName("sample_rate")] public required int SampleRate { get; init; }
    [JsonPropertyName("languages")] public required IReadOnlyDictionary<string, KittenLanguage> Languages { get; init; }
    [JsonPropertyName("voices")] public required IReadOnlyDictionary<string, IReadOnlyList<KittenVoice>> Voices { get; init; }

    public static KittenConfig Load(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize(stream, VoiceJsonContext.Default.KittenConfig)
            ?? throw new InvalidDataException("The voice's config.json is empty.");
    }
}
