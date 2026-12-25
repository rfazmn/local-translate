using System.Text;
using System.Text.Json;
using Microsoft.ML.Tokenizers;

namespace LocalTranslate.Engines.Onnx;

internal sealed class MarianTokenizer
{
    private const char WordStart = '\u2581';
    private const string UnknownPiece = "<unk>";

    private readonly SentencePieceTokenizer _sentencePiece;
    private readonly Dictionary<string, int> _ids;
    private readonly string[] _pieces;
    private readonly int _unknownId;

    private MarianTokenizer(SentencePieceTokenizer sentencePiece, Dictionary<string, int> ids)
    {
        _sentencePiece = sentencePiece;
        _ids = ids;
        _unknownId = ids[UnknownPiece];
        _pieces = new string[ids.Values.Max() + 1];
        foreach (var (piece, id) in ids)
        {
            _pieces[id] = piece;
        }
    }

    public static MarianTokenizer Load(string sentencePiecePath, string vocabularyPath)
    {
        using var model = File.OpenRead(sentencePiecePath);
        using var vocabulary = File.OpenRead(vocabularyPath);
        var ids = JsonSerializer.Deserialize(vocabulary, EngineJsonContext.Default.DictionaryStringInt32)
            ?? throw new InvalidDataException("The model's vocab.json is empty.");
        return new MarianTokenizer(SentencePieceTokenizer.Create(model, addBeginningOfSentence: false, addEndOfSentence: false), ids);
    }

    public int GetId(string piece) =>
        _ids.TryGetValue(piece, out var id) ? id : throw new InvalidDataException($"The model does not know the marker '{piece}'.");

    public List<int> Encode(string text)
    {
        var result = new List<int>();
        foreach (var token in _sentencePiece.EncodeToTokens(NormalizePunctuation(text), out _))
        {
            var id = _ids.GetValueOrDefault(token.Value, _unknownId);
            if (id == _unknownId && result.Count > 0 && result[^1] == _unknownId)
            {
                continue;
            }

            result.Add(id);
        }

        return result;
    }

    public string Decode(IEnumerable<int> ids)
    {
        var builder = new StringBuilder();
        foreach (var id in ids)
        {
            if (id != _unknownId && id < _pieces.Length)
            {
                builder.Append(_pieces[id]);
            }
        }

        return builder.Replace(WordStart, ' ').ToString().Trim();
    }

    private static string NormalizePunctuation(string text) => text
        .Replace('“', '"').Replace('”', '"').Replace('„', '"').Replace('«', '"').Replace('»', '"')
        .Replace('‘', '\'').Replace('’', '\'').Replace('‚', '\'')
        .Replace('–', '-').Replace("—", " - ").Replace("…", "...").Replace('\u00A0', ' ');
}
