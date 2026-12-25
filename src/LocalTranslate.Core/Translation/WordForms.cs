using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

internal static partial class WordForms
{
    private static readonly FrozenDictionary<string, string[]> Questions = new Dictionary<string, string[]>
    {
        ["en"] = ["{0}", "to {0}", "the {0}", "{0}."],
        ["tr"] = ["{0}", "bir {0}", "{0}."],
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, string[]> LeadingWords = new Dictionary<string, string[]>
    {
        ["en"] = ["to", "the", "a", "an", "one", "some", "it's", "it is", "he's", "she's", "that's"],
        ["tr"] = ["bir"],
        ["de"] = ["der", "die", "das", "den", "dem", "ein", "eine", "einen", "zu"],
        ["fr"] = ["le", "la", "les", "un", "une", "des", "de"],
        ["es"] = ["el", "la", "los", "las", "un", "una", "a"],
        ["it"] = ["il", "lo", "la", "i", "gli", "le", "un", "uno", "una", "a"],
        ["pt"] = ["o", "a", "os", "as", "um", "uma"],
        ["nl"] = ["de", "het", "een", "om te", "te"],
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, string[]> Connectors = new Dictionary<string, string[]>
    {
        ["en"] = ["of", "for", "in", "on", "with", "is", "are", "you", "i", "let's", "i'm"],
        ["tr"] = ["için", "kadar", "gibi", "hakkında", "olarak", "ile", "çok"],
    }.ToFrozenDictionary();

    private static readonly string[] TurkishVerbEndings = ["mak", "mek", "ma", "me", "ın", "in", "un", "ün", "ıyor", "iyor", "uyor", "üyor"];

    private static readonly string[] EnglishEndings = ["s", "es", "ed", "d", "ing", "er", "ly"];

    public static IEnumerable<string> QuestionsFor(string text, string language)
    {
        var forms = text.Any(char.IsWhiteSpace) ? ["{0}"] : Questions.GetValueOrDefault(language, ["{0}", "{0}."]);
        return forms.Select(form => string.Format(CultureInfo.InvariantCulture, form, text));
    }

    public static string Clean(string text, string language)
    {
        var word = text.Trim().TrimStart('-', '&', '♪', '¿', '¡', '"').TrimEnd('.', '!', '?', ',', ';', ':', '…', '"', '-', '–', ' ').Trim();
        if (language == "tr")
        {
            word = TurkishNameEnding().Replace(word, "");
        }

        var leads = LeadingWords.GetValueOrDefault(language, []);
        while (leads.FirstOrDefault(l => word.StartsWith(l + " ", StringComparison.OrdinalIgnoreCase)) is { } lead)
        {
            word = word[(lead.Length + 1)..].Trim();
        }

        return word;
    }

    public static bool IsPhrase(string text, string language) =>
        text.Split(' ') is { Length: > 1 } words && words.Any(w => Connectors.GetValueOrDefault(language, []).Contains(w));

    public static bool IsBasicForm(string word, string language) =>
        language == "tr" && word.Length > 4 && (word.EndsWith("mak", StringComparison.Ordinal) || word.EndsWith("mek", StringComparison.Ordinal));

    public static bool AreRelated(string first, string second, string language)
    {
        if (language == "tr" && IsBasicForm(first, language) != IsBasicForm(second, language))
        {
            (first, second) = (VerbStem(first), VerbStem(second));
        }

        var (shorter, longer) = first.Length <= second.Length ? (first, second) : (second, first);
        var shared = 0;
        while (shared < shorter.Length && shorter[shared] == longer[shared])
        {
            shared++;
        }

        if (shared == shorter.Length)
        {
            return shorter.Length > 2 ? !longer[shared..].Contains(' ') : language == "en" && EnglishEndings.Contains(longer[shared..]);
        }

        return shared == shorter.Length - 1 && shorter.Length > 3
            && (shorter[^1] is 'e' or 'y' || (language == "tr" && shorter[^1] is 'k' or 'p' or 't' or 'ç'));
    }

    [GeneratedRegex(@"['’]\p{L}+$")]
    private static partial Regex TurkishNameEnding();

    private static string VerbStem(string word)
    {
        var ending = TurkishVerbEndings.FirstOrDefault(e => word.Length > e.Length + 2 && word.EndsWith(e, StringComparison.Ordinal));
        return ending is null ? word : word[..^ending.Length];
    }
}
