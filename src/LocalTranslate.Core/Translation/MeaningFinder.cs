using System.Buffers;
using System.Globalization;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Translation;

public sealed partial class MeaningFinder(LanguagePair pair, MeaningFinder.Alternatives forward, MeaningFinder.Alternatives? backward)
{
    public delegate Task<IReadOnlyList<RankedText>> Alternatives(string text, int count, CancellationToken cancellationToken);

    public const int MaxMeanings = 10;
    private const int MaxWords = 4;
    private const int MaxLength = 40;
    private const int AlternativesPerQuestion = 12;
    private const int BackTranslations = 6;
    private const int SameAsShown = 4;
    private const float MinimumScore = 0.05f;
    private const float ClearScore = 0.5f;
    private const int MaxUnconfirmed = 3;

    private static readonly SearchValues<char> NotInWord = SearchValues.Create("\r\n.!?,;:/@#()");

    private readonly CultureInfo _source = CultureInfo.GetCultureInfo(pair.Source);
    private readonly CultureInfo _target = CultureInfo.GetCultureInfo(pair.Target);

    private sealed class Group(string text, float score)
    {
        public string Text { get; set; } = text;
        public float Score { get; set; } = score;
        public bool IsClear { get; set; }
        public IReadOnlyList<string> SameAs { get; set; } = [];
        public bool IsConfirmed { get; set; }
    }

    public static bool CanLookUp(string text)
    {
        var word = text.Trim();
        return word.Length is > 1 and <= MaxLength
            && word.Any(char.IsLetter)
            && word.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length <= MaxWords
            && !word.AsSpan().ContainsAny(NotInWord)
            && KeptEdges.Split(word) is { Before: "", After: "" };
    }

    public async Task<IReadOnlyList<Meaning>> FindAsync(string text, CancellationToken cancellationToken)
    {
        var word = text.Trim();
        var isCapitalized = char.IsUpper(word[0]) && !word.Skip(1).Any(char.IsUpper);
        var asked = isCapitalized ? word.ToLower(_source) : word;
        var groups = await CollectAsync(word, asked, cancellationToken).ConfigureAwait(false);
        var candidates = groups.OrderByDescending(g => g.Score).Take(MaxMeanings + 4).ToList();
        if (backward is not null)
        {
            foreach (var group in candidates)
            {
                await ConfirmAsync(group, asked, cancellationToken).ConfigureAwait(false);
            }

            candidates = candidates.Any(g => g.IsConfirmed)
                ? [.. candidates.Where(g => g.IsConfirmed)]
                : [.. candidates.Where(g => g.IsClear).Take(MaxUnconfirmed)];
        }

        if (candidates.Count == 0)
        {
            return [];
        }

        var ranked = candidates.OrderByDescending(Rank).Take(MaxMeanings).ToArray();
        var top = Rank(ranked[0]);
        return [.. ranked.Select(g => new Meaning(g.Text, g.SameAs, Rank(g) > top / 2 ? 3 : Rank(g) > top / 6 ? 2 : 1))];
    }

    private static float Rank(Group group) => group.IsConfirmed ? group.Score : group.Score / 3;

    private async Task<List<Group>> CollectAsync(string word, string asked, CancellationToken cancellationToken)
    {
        var seen = new Dictionary<string, (string Text, float Best, float Sum, int Count)>();
        var questions = WordForms.QuestionsFor(asked, pair.Source);
        foreach (var question in word == asked ? questions : questions.Append(word))
        {
            foreach (var (answer, score) in await forward(question, AlternativesPerQuestion, cancellationToken).ConfigureAwait(false))
            {
                var text = WordForms.Clean(answer, pair.Target);
                var key = text.ToLower(_target);
                if (score < MinimumScore || HasStrayCapital().IsMatch(text) || !IsPlausible(key, asked))
                {
                    continue;
                }

                var known = seen.GetValueOrDefault(key, (Text: text, Best: 0, Sum: 0, Count: 0));
                var isBetterForm = pair.Target == "de" ? score > known.Best : char.IsLower(text[0]);
                seen[key] = (isBetterForm ? text : known.Text, Math.Max(known.Best, score), known.Sum + score, known.Count + 1);
            }
        }

        var groups = new List<Group>();
        foreach (var (text, best, sum, count) in seen.Values.OrderByDescending(s => s.Sum))
        {
            var shown = pair.Target == "de" ? text : char.IsLower(word[0]) ? text.ToLower(_target) : char.ToUpper(text[0], _target) + text[1..];
            if (groups.Find(g => WordForms.AreRelated(g.Text.ToLower(_target), shown.ToLower(_target), pair.Target)) is not { } group)
            {
                groups.Add(new Group(shown, sum) { IsClear = best >= ClearScore || count > 1 });
            }
            else
            {
                group.Score += sum / 4;
                group.IsClear = true;
                if (WordForms.IsBasicForm(shown, pair.Target) && !WordForms.IsBasicForm(group.Text, pair.Target))
                {
                    group.Text = shown;
                }
            }
        }

        return groups;
    }

    private bool IsPlausible(string answer, string asked)
    {
        var words = asked.Count(char.IsWhiteSpace);
        return answer.Length > 0
            && answer.Any(char.IsLetterOrDigit)
            && !answer.AsSpan().ContainsAny(NotInWord)
            && answer.Count(char.IsWhiteSpace) <= words + 1
            && (words > 0 || !WordForms.IsPhrase(answer, pair.Target))
            && !answer.Equals(asked.ToLower(_source), StringComparison.Ordinal);
    }

    [GeneratedRegex(@"(?:^|\s)(?:\p{Ll}+\p{Lu}|\p{Lu}{2}\p{Ll})")]
    private static partial Regex HasStrayCapital();

    private async Task ConfirmAsync(Group group, string asked, CancellationToken cancellationToken)
    {
        var answers = await backward!(group.Text, BackTranslations, cancellationToken).ConfigureAwait(false);
        var wanted = asked.ToLower(_source);
        var words = answers
            .Where(a => a.Score >= MinimumScore)
            .Select(a => WordForms.Clean(a.Text, pair.Source).ToLower(_source))
            .Where(w => w.Any(char.IsLetter) && !w.AsSpan().ContainsAny(NotInWord) && !w.Equals(group.Text, StringComparison.OrdinalIgnoreCase))
            .Where(w => w == wanted || (w.Count(char.IsWhiteSpace) <= wanted.Count(char.IsWhiteSpace) + 1 && !WordForms.IsPhrase(w, pair.Source)))
            .Distinct()
            .ToArray();
        group.IsConfirmed = words.Any(w => w == wanted || WordForms.AreRelated(w, wanted, pair.Source));
        var shown = new List<string>();
        foreach (var candidate in words)
        {
            if (candidate == wanted || !shown.Any(s => WordForms.AreRelated(s, candidate, pair.Source)))
            {
                shown.Add(candidate);
            }
        }

        group.SameAs = [.. shown.Take(SameAsShown)];
    }
}
