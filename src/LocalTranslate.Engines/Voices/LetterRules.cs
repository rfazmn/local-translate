using System.Text;
using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed class LetterRules
{
    public const char Stress = 'ˈ';
    public const char WeakStress = 'ˌ';

    private readonly (Regex Pattern, string Sound)[] _rules;

    private LetterRules((Regex Pattern, string Sound)[] rules) => _rules = rules;

    public static LetterRules Parse(string vowels, string rules) => new([.. rules
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Select(rule => (rule, split: rule.LastIndexOf('=')))
        .Select(r => (ToPattern(r.rule[..r.split], vowels), r.rule[(r.split + 1)..].Replace('_', ' ')))]);

    public string Apply(string word)
    {
        var result = new StringBuilder();
        for (var position = 0; position < word.Length;)
        {
            if (word[position] is Stress or WeakStress)
            {
                result.Append(word[position++]);
                continue;
            }

            var next = position + 1;
            foreach (var (pattern, sound) in _rules)
            {
                if (pattern.Match(word, position) is { Success: true, Length: > 0 } match)
                {
                    result.Append(sound);
                    next = position + match.Length;
                    break;
                }
            }

            position = next;
        }

        return result.ToString();
    }

    private static Regex ToPattern(string rule, string vowels) => new(
        @"\G(?:" + rule.Replace("V", $"[{Stress}{WeakStress}]?[{vowels}]", StringComparison.Ordinal).Replace("C", $"[^{vowels}{Stress}{WeakStress}]", StringComparison.Ordinal) + ")",
        RegexOptions.CultureInvariant);
}
