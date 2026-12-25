using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Onnx;

internal sealed record MarianConfig
{
    [JsonPropertyName("d_model")] public required int ModelSize { get; init; }
    [JsonPropertyName("decoder_layers")] public required int DecoderLayers { get; init; }
    [JsonPropertyName("decoder_attention_heads")] public required int DecoderHeads { get; init; }
    [JsonPropertyName("vocab_size")] public required int VocabularySize { get; init; }
    [JsonPropertyName("eos_token_id")] public required int EndToken { get; init; }
    [JsonPropertyName("pad_token_id")] public required int PadToken { get; init; }
    [JsonPropertyName("decoder_start_token_id")] public required int StartToken { get; init; }
    [JsonPropertyName("max_length")] public int MaxLength { get; init; } = 512;

    [JsonIgnore] public int HeadSize => ModelSize / DecoderHeads;

    public static MarianConfig Load(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize(stream, EngineJsonContext.Default.MarianConfig)
            ?? throw new InvalidDataException("The model's config.json is empty.");
    }
}
