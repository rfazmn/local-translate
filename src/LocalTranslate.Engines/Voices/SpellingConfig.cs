using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Voices;

internal sealed record SpellingConfig
{
    [JsonPropertyName("d_model")] public required int ModelSize { get; init; }
    [JsonPropertyName("max_position_embeddings")] public required int MaxLength { get; init; }
    [JsonPropertyName("decoder_start_token_id")] public required int StartToken { get; init; }
    [JsonPropertyName("eos_token_id")] public required int EndToken { get; init; }
    [JsonPropertyName("grapheme_chars")] public required string Letters { get; init; }
    [JsonPropertyName("phoneme_chars")] public required string Phonemes { get; init; }

    public static SpellingConfig Load(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize(stream, VoiceJsonContext.Default.SpellingConfig)
            ?? throw new InvalidDataException("The configuration of the spelling model is empty.");
    }
}
