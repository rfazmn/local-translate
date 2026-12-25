using System.Globalization;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Translation;

internal static class DirectionCheck
{
    private const double ClearDifference = 0.3;
    private const int LongWord = 6;

    public static bool IsReversed(string text, LanguagePair pair, IReadOnlyList<RankedText> forward, IReadOnlyList<RankedText> backward) =>
        CopiedShare(text, pair.Source, forward) > CopiedShare(text, pair.Target, backward) + ClearDifference;

    private static double CopiedShare(string text, string language, IReadOnlyList<RankedText> answers)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        var word = text.Trim().ToLower(culture);
        var allowed = word.Length >= LongWord ? 2 : 1;
        var total = answers.Sum(a => a.Score);
        var copied = answers.Where(a => Distance(word, WordForms.Clean(a.Text, language).ToLower(culture)) <= allowed).Sum(a => a.Score);
        return total > 0 ? copied / total : 0;
    }

    private static int Distance(string first, string second)
    {
        var row = Enumerable.Range(0, second.Length + 1).ToArray();
        for (var i = 1; i <= first.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= second.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j], row[j - 1]) + 1, diagonal + (first[i - 1] == second[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }

        return row[^1];
    }
}
