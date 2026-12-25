namespace LocalTranslate.Engines.Onnx;

internal static class MarianFiles
{
    public const string Config = "config.json";
    public const string TokenizerConfig = "tokenizer_config.json";
    public const string Vocabulary = "vocab.json";
    public const string SourcePieces = "source.spm";
    public const string TargetPieces = "target.spm";
    public const string OnnxFolder = "onnx";
    public const string Encoder = "encoder_model";
    public const string Decoder = "decoder_model_merged";
    public const string EncoderPath = $"{OnnxFolder}/{Encoder}_quantized.onnx";
    public const string DecoderPath = $"{OnnxFolder}/{Decoder}_quantized.onnx";
}
