using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Words;

public sealed class WordRules
{
    private const string StandIn = "Zorvex";

    private static readonly char[] EndMarks = ['.', '!', '?', '…', ',', ';', ':'];

    private readonly WordRule[] _rules;

    private WordRules(WordRule[] rules) => _rules = rules;

    public static WordRules For(IEnumerable<WordEntry> entries, LanguagePair pair)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return new WordRules([.. entries
            .Select(e => (e.FirstLanguage, e.SecondLanguage) switch
            {
                var (first, second) when first == pair.Source && second == pair.Target => (From: e.First, To: e.Second),
                var (first, second) when first == pair.Target && second == pair.Source => (From: e.Second, To: e.First),
                _ => default,
            })
            .Where(e => e.From is not null && seen.Add(e.From))
            .OrderByDescending(e => e.From.Length)
            .Select(e => new WordRule(e.From, e.To, pair))]);
    }

    public string? FindWhole(string text)
    {
        var words = text.TrimEnd(EndMarks);
        return words.Length > 0 && _rules.FirstOrDefault(r => r.IsWholeText(words)) is { } rule
            ? rule.TranslateWhole(words) + text[words.Length..]
            : null;
    }

    public async Task<string> TranslateAsync(string sentence, Func<string, Task<string>> translate)
    {
        var plain = await translate(sentence).ConfigureAwait(false);
        var rules = _rules.Where(r => r.IsIn(sentence)).ToArray();
        if (rules.All(r => r.IsKept(plain)))
        {
            return plain;
        }

        var switched = await translate(rules.Aggregate(sentence, (text, rule) => rule.PutInto(text, rule.Wanted))).ConfigureAwait(false);
        if (rules.All(r => r.IsKept(switched)))
        {
            return switched;
        }

        var withStandIn = await translate(PutStandIns(sentence, rules)).ConfigureAwait(false);
        var result = rules.Select((rule, i) => (rule, Name: NameOf(i))).Reverse().Aggregate(withStandIn, (text, item) => item.rule.ReplaceStandIn(text, item.Name));
        return rules.Count(r => r.IsKept(result)) > rules.Count(r => r.IsKept(switched)) ? result
            : rules.Any(r => r.IsKept(switched)) ? switched
            : plain;
    }

    public string FixCapitals(string translation) => _rules.Aggregate(translation, (text, rule) => rule.FixCapitals(text));

    private static string PutStandIns(string sentence, WordRule[] rules) =>
        rules.Select((rule, i) => (rule, Name: NameOf(i))).Aggregate(sentence, (text, item) => item.rule.PutInto(text, item.Name));

    private static string NameOf(int index) => index == 0 ? StandIn : StandIn + (char)('a' + (index % 26));
}
