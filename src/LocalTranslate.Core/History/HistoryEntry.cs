using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.History;

public sealed record HistoryEntry(DateTimeOffset Time, string SourceLanguage, string TargetLanguage, string Text, string Translation)
{
    public LanguagePair Pair => new(SourceLanguage, TargetLanguage);

    public bool IsEditOf(HistoryEntry earlier)
    {
        var shorter = Math.Min(Text.Length, earlier.Text.Length);
        var start = 0;
        while (start < shorter && Text[start] == earlier.Text[start])
        {
            start++;
        }

        var end = 0;
        while (end < shorter - start && Text[^(end + 1)] == earlier.Text[^(end + 1)])
        {
            end++;
        }

        return (start + end) * 2 >= shorter;
    }
}
