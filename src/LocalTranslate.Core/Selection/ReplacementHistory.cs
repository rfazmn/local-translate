using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Selection;

public sealed class ReplacementHistory
{
    public const int MaxEntries = 20;

    private readonly List<(string Replacement, string Original, LanguagePair Pair)> _entries = [];

    public void Add(string original, string replacement, LanguagePair pair)
    {
        var key = Normalize(replacement);
        _entries.RemoveAll(e => e.Replacement == key);
        _entries.Add((key, original, pair));
        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveAt(0);
        }
    }

    public (string Original, LanguagePair Pair)? Find(string text)
    {
        var key = Normalize(text);
        var index = _entries.FindIndex(e => e.Replacement == key);
        return index < 0 ? null : (_entries[index].Original, _entries[index].Pair);
    }

    public void Clear() => _entries.Clear();

    private static string Normalize(string text) => text.ReplaceLineEndings("\n").Trim();
}
