using System.Text.Json;
using Microsoft.ML.Tokenizers;

namespace LocalTranslate.Engines.Onnx;

internal static class TargetVocabulary
{
    public static int[] Load(string modelFolder)
    {
        var config = MarianConfig.Load(Path.Combine(modelFolder, MarianFiles.Config));
        var targetPieces = Path.Combine(modelFolder, MarianFiles.TargetPieces);
        if (!File.Exists(targetPieces))
        {
            return [.. Enumerable.Range(0, config.VocabularySize)];
        }

        using var vocabulary = File.OpenRead(Path.Combine(modelFolder, MarianFiles.Vocabulary));
        var ids = JsonSerializer.Deserialize(vocabulary, EngineJsonContext.Default.DictionaryStringInt32)
            ?? throw new InvalidDataException("The model's vocab.json is empty.");
        using var pieces = File.OpenRead(targetPieces);
        return [.. SentencePieceTokenizer.Create(pieces, addBeginningOfSentence: false, addEndOfSentence: false).Vocabulary.Keys
            .Where(ids.ContainsKey)
            .Select(piece => ids[piece])
            .Append(config.EndToken)
            .Append(config.PadToken)
            .Distinct()
            .Order()];
    }
}
