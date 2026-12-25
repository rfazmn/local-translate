using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

public static partial class WritingStyle
{
    public static string Prepare(string source, string language, bool followsLaughter = false)
    {
        if (IsShouting(source))
        {
            var lower = source.ToLower(Culture(language));
            return ToUpper(lower[0], language) + lower[1..];
        }

        return IsCasual(source, followsLaughter) && source.Any(char.IsWhiteSpace) ? ToUpper(source[0], language) + source[1..] : source;
    }

    public static string Apply(string source, string translation, string language, bool followsLaughter = false)
    {
        var text = translation.Trim();
        if (text.StartsWith("- ", StringComparison.Ordinal) && !source.StartsWith('-'))
        {
            text = text[2..];
        }

        if (text.Length == 0)
        {
            return text;
        }

        if (char.IsLetterOrDigit(source[^1]) && EndsWithAddedPeriod(text))
        {
            text = text[..^1];
        }
        else if (Emphasis().Match(source) is { Success: true } marks)
        {
            text = LastMarks().Replace(text, "") + marks.Value;
        }

        if (IsShouting(source))
        {
            return text.ToUpper(Culture(language));
        }

        if (!IsCasual(source, followsLaughter) || !StartsLikeSentence(text, language))
        {
            return text;
        }

        return (StartsWithSameWord(source, text) ? source[0] : ToLower(text[0], language)) + text[1..];
    }

    private static bool EndsWithAddedPeriod(string text) =>
        text.EndsWith('.') && !text.EndsWith("..", StringComparison.Ordinal) && !Abbreviation().IsMatch(text);

    private static bool IsShouting(string source) =>
        !source.Any(char.IsLower) && Words(source).Count(w => w.Count(char.IsUpper) > 1) > 1;

    private static bool IsCasual(string source, bool followsLaughter) =>
        (followsLaughter || char.IsLower(source[0])) && !Words(source).Any(w => w != "I" && w.Any(char.IsUpper));

    private static bool StartsLikeSentence(string text, string language) =>
        text.Length > 1 && char.IsUpper(text[0])
        && (char.IsLower(text[1]) || (char.IsWhiteSpace(text[1]) && (text[0], language) != ('I', "en")));

    private static bool StartsWithSameWord(string source, string text) =>
        Words(source)[0].Equals(Words(text)[0], StringComparison.OrdinalIgnoreCase);

    private static string[] Words(string text) => text.Split([' ', '\'', '’']);

    private static CultureInfo Culture(string language) => CultureInfo.GetCultureInfo(language);

    private static char ToUpper(char letter, string language) => char.ToUpper(letter, Culture(language));

    private static char ToLower(char letter, string language) => char.ToLower(letter, Culture(letter == 'İ' ? "tr" : language));

    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:\p{L}\.){2,}$")]
    private static partial Regex Abbreviation();

    [GeneratedRegex(@"[!?]{2,}$")]
    private static partial Regex Emphasis();

    [GeneratedRegex(@"[.!?…]+$")]
    private static partial Regex LastMarks();
}
