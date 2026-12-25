using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Translation;

public sealed class SentenceFrame
{
    private readonly string _before;
    private readonly string _words;
    private readonly string _after;
    private readonly bool _followsLaughter;
    private readonly LanguagePair _pair;

    private SentenceFrame(string before, string words, string after, LanguagePair pair)
    {
        (_words, _pair) = (words, pair);
        _followsLaughter = before.Any(char.IsLetter);
        _before = LaughterScript.Fit(before, pair);
        _after = LaughterScript.Fit(after, pair);
        Input = WritingStyle.Prepare(ChatWords.Expand(words, pair.Source), pair.Source, _followsLaughter);
    }

    public string Input { get; }

    public static SentenceFrame? TryCreate(string text, LanguagePair pair)
    {
        var (before, words, after) = KeptEdges.Split(text);
        if (words.Length == 0)
        {
            return null;
        }

        var (clean, emoji) = KeptEdges.TakeOutEmoji(words);
        return new SentenceFrame(before, clean, emoji.Length > 0 ? $" {emoji}{after}" : after, pair);
    }

    public string Words => _words;

    public string Surround(string translation) => _before + translation + _after;

    public string Finish(string translation) =>
        _before + Amounts.Restore(_words, WritingStyle.Apply(_words, translation, _pair.Target, _followsLaughter)) + _after;
}
