using System.Globalization;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Words;

internal sealed class WordRule
{
    private const string Apostrophes = "'’";
    private const string ChangingEndings = "kpçt";

    private readonly CultureInfo _source;
    private readonly CultureInfo _target;
    private readonly string _from;
    private readonly string _to;
    private readonly Regex _inSource;
    private readonly Regex _inTarget;

    public WordRule(string from, string to, LanguagePair pair)
    {
        (_from, _to) = (from, to);
        _source = CultureInfo.GetCultureInfo(pair.Source);
        _target = CultureInfo.GetCultureInfo(pair.Target);
        _inSource = new Regex($@"(?<![\p{{L}}\p{{N}}]){Pattern(from, _source)}(?![\p{{L}}\p{{N}}])", RegexOptions.CultureInvariant);
        var canChange = pair.Target == "tr" && to.Length > 3 && ChangingEndings.Contains(to[^1]);
        _inTarget = new Regex($@"(?<![\p{{L}}\p{{N}}]){Pattern(canChange ? to[..^1] : to, _target)}", RegexOptions.CultureInvariant);
    }

    public string Wanted => _to;

    public bool IsWholeText(string text) => _source.CompareInfo.Compare(text, _from, CompareOptions.IgnoreCase) == 0;

    public string TranslateWhole(string text) =>
        char.IsUpper(text[0]) && char.IsLower(_from[0]) ? char.ToUpper(_to[0], _target) + _to[1..] : _to;

    public bool IsIn(string source) => _inSource.IsMatch(source);

    public string PutInto(string source, string word) => _inSource.Replace(source, word.Replace("$", "$$", StringComparison.Ordinal));

    public bool IsKept(string translation) => _inTarget.IsMatch(translation);

    public string FixCapitals(string translation) => _to.Any(char.IsUpper)
        ? Regex.Replace(translation, $@"(?<![\p{{L}}\p{{N}}]){Pattern(_to, _target)}(?![\p{{L}}\p{{N}}])", _to.Replace("$", "$$", StringComparison.Ordinal), RegexOptions.CultureInvariant)
        : translation;

    public string ReplaceStandIn(string translation, string standIn)
    {
        var ending = _to.Any(char.IsUpper) ? "" : $"(?:[{Apostrophes}](?=\\p{{Ll}}))?";
        return Regex.Replace(translation, Regex.Escape(standIn) + ending, _to.Replace("$", "$$", StringComparison.Ordinal), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string Pattern(string text, CultureInfo culture) => string.Concat(text.Select(c =>
        char.IsWhiteSpace(c) ? "\\s+"
        : Apostrophes.Contains(c) ? $"[{Apostrophes}]"
        : char.IsLetter(c) ? $"[{char.ToLower(c, culture)}{char.ToUpper(c, culture)}]"
        : Regex.Escape(c.ToString())));
}
