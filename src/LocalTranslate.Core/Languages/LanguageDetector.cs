using LocalTranslate.Core.Translation;

namespace LocalTranslate.Core.Languages;

public static class LanguageDetector
{
    private const double StrongLetterScore = 3;
    private const double WeakLetterScore = 0.75;
    private const double WordScore = 2;
    private const double EndingScore = 0.75;
    private const double ClearLead = 1.25;
    private const double ClearDistance = 1;
    private const int MaxWords = 200;

    private static readonly Dictionary<string, double> WordScores = LanguageProfiles.All
        .SelectMany(p => p.Words)
        .GroupBy(w => w, StringComparer.Ordinal)
        .ToDictionary(g => g.Key, g => WordScore / g.Count(), StringComparer.Ordinal);

    public static IReadOnlyCollection<string> SupportedLanguages { get; } = [.. LanguageProfiles.All.Select(p => p.Code)];

    public static string? Detect(string text, IReadOnlyCollection<string> expected)
    {
        var scores = LanguageProfiles.All.Select(p => (p.Code, Score: 0.0)).ToArray();
        foreach (var word in Words(text).Take(MaxWords))
        {
            for (var i = 0; i < scores.Length; i++)
            {
                scores[i].Score += Score(word, LanguageProfiles.All[i]);
            }
        }

        var likely = Best(scores.Where(s => expected.Contains(s.Code)));
        var other = Best(scores.Where(s => !expected.Contains(s.Code)));
        if (other.Code is not null && other.Score > likely.Score * ClearLead + ClearDistance)
        {
            return other.Code;
        }

        return likely.Code;
    }

    private static (string? Code, double Score) Best(IEnumerable<(string Code, double Score)> scores)
    {
        var sorted = scores.OrderByDescending(s => s.Score).Take(2).ToArray();
        if (sorted.Length == 0 || sorted[0].Score <= 0)
        {
            return default;
        }

        return sorted.Length == 2 && sorted[1].Score >= sorted[0].Score ? (null, sorted[0].Score) : sorted[0];
    }

    private static double Score(string word, LanguageProfile profile)
    {
        double score = 0;
        foreach (var c in word)
        {
            if (profile.StrongLetters.Contains(c))
            {
                score += StrongLetterScore;
            }
            else if (profile.WeakLetters.Contains(c))
            {
                score += WeakLetterScore;
            }
        }

        score += WordsIn(word).Where(profile.Words.Contains).Sum(w => WordScores[w]);
        score += ChatWords.Contains(word, profile.Code) ? WordScore : 0;

        foreach (var ending in profile.Endings)
        {
            if (word.Length > ending.Length + 1 && word.EndsWith(ending, StringComparison.Ordinal))
            {
                score += EndingScore;
                break;
            }
        }

        return score;
    }

    private static IEnumerable<string> WordsIn(string word)
    {
        yield return word;
        var apostrophe = word.IndexOf('\'');
        if (apostrophe > 0 && apostrophe < word.Length - 1)
        {
            yield return word[..(apostrophe + 1)];
            yield return word[(apostrophe + 1)..];
        }
    }

    private static IEnumerable<string> Words(string text)
    {
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var isWordChar = i < text.Length && (char.IsLetter(text[i]) || (start >= 0 && text[i] is '\'' or '’'));
            if (isWordChar)
            {
                if (start < 0)
                {
                    start = i;
                }
            }
            else if (start >= 0)
            {
                yield return Lower(text[start..i]);
                start = -1;
            }
        }
    }

    private static string Lower(string word) => word.Replace('İ', 'i').Replace('’', '\'').ToLowerInvariant();
}
