using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Translation;

public static partial class LaughterScript
{
    private const string Latin = "haeioiHAEIOI";
    private const string Cyrillic = "хаеиоіХАЕИОІ";

    private static readonly HashSet<string> CyrillicLanguages = new(StringComparer.Ordinal) { "ru", "uk" };

    public static string Fit(string text, LanguagePair pair) =>
        (CyrillicLanguages.Contains(pair.Source), CyrillicLanguages.Contains(pair.Target)) switch
        {
            (false, true) => LatinLaughter().Replace(text, m => Write(m.Value, Latin, Cyrillic)),
            (true, false) => CyrillicLaughter().Replace(text, m => Write(m.Value, Cyrillic, Latin)),
            _ => text,
        };

    private static string Write(string laughter, string from, string to) => string.Concat(laughter.Select(c => to[from.IndexOf(c, StringComparison.Ordinal)]));

    [GeneratedRegex(@"(?<![\p{L}\p{N}#_/.:@-])[haeio]*h[aeio]+h[haeio]*(?![\p{L}\p{N}_/.@-]*[\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LatinLaughter();

    [GeneratedRegex(@"(?<![\p{L}\p{N}#_/.:@-])[хаеиоі]*х[аеиоі]+х[хаеиоі]*(?![\p{L}\p{N}_/.@-]*[\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CyrillicLaughter();
}
