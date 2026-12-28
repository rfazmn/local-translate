using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class SpokenText(SpeechProfile profile)
{
    private const int MaxSpelledLength = 5;
    private const int MaxSpelledWithVowels = 3;
    private const string PercentSign = "%";

    private readonly string[] _months = profile.Months.Split(' ');
    private readonly Dictionary<string, string> _abbreviations = WordTable.Parse(profile.Abbreviations);
    private readonly Dictionary<string, string> _units = WordTable.Parse(profile.Units);
    private readonly Dictionary<string, string> _unitPlurals = WordTable.Parse(profile.UnitPlurals);
    private readonly Dictionary<char, string> _letterNames = WordTable.ParseLetters(profile.LetterNames);

    public string Spell(string text)
    {
        var spoken = text.Replace('’', '\'').Replace('‘', '\'');
        spoken = WebAddress().Replace(spoken, $" {profile.Link} ");
        spoken = LetterAndDigit().Replace(spoken, " ");
        spoken = Date().Replace(spoken, SpellDate);
        spoken = Time().Replace(spoken, SpellTime);
        spoken = Range().Replace(spoken, profile.Range.Length > 0 ? $"$1 {profile.Range} " : "$1 ");
        spoken = Leading().Replace(spoken, m => m.Groups[1].Value == PercentSign ? Percent(m.Groups[2].Value) : Measure(m.Groups[2].Value, m.Groups[1].Value));
        spoken = Trailing().Replace(spoken, m => Minus(m) + (m.Groups[3].Value == PercentSign
            ? Percent(m.Groups[2].Value)
            : _units.ContainsKey(m.Groups[3].Value) ? Measure(m.Groups[2].Value, m.Groups[3].Value) : $"{Amount(m.Groups[2].Value)} {m.Groups[3].Value}"));
        spoken = Fraction().Replace(spoken, m => $"{Number(m.Groups[1].Value)} {profile.Fraction} {Number(m.Groups[2].Value)}");
        spoken = OrdinalSign().Replace(spoken, m => profile.Numbers.Ordinal(m.Groups[1].Value));
        if (profile.HasOrdinalDots)
        {
            spoken = OrdinalDot().Replace(spoken, m => profile.Numbers.Ordinal(m.Groups[1].Value));
        }

        spoken = AnyNumber().Replace(spoken, m => Minus(m) + Amount(m.Groups[2].Value));
        spoken = Abbreviation().Replace(spoken, m => _abbreviations.TryGetValue(m.Groups[1].Value.ToLowerInvariant(), out var full) ? full : m.Value);
        if (spoken.Any(char.IsLower))
        {
            spoken = Acronym().Replace(spoken, m => IsSpelled(m.Value) ? string.Join(' ', m.Value.Select(c => _letterNames[c])) : m.Value);
        }

        return spoken.Replace("&", $" {profile.And} ", StringComparison.Ordinal).Replace("+", $" {profile.Plus} ", StringComparison.Ordinal)
            .Replace("=", $" {profile.EqualTo} ", StringComparison.Ordinal).Replace("@", $" {profile.At} ", StringComparison.Ordinal)
            .Replace(" - ", " — ", StringComparison.Ordinal).Replace(" – ", " — ", StringComparison.Ordinal);
    }

    private string SpellDate(Match date)
    {
        if (int.Parse(date.Groups[2].Value, CultureInfo.InvariantCulture) is not (>= 1 and <= 12 and var month))
        {
            return date.Value;
        }

        var day = date.Groups[1].Value.TrimStart('0');
        return string.Format(
            CultureInfo.InvariantCulture, profile.Date, profile.HasOrdinalDays ? profile.Numbers.Ordinal(day) : Number(day), _months[month - 1], Number(date.Groups[3].Value));
    }

    private string SpellTime(Match time)
    {
        var hour = Number(time.Groups[1].Value is "00" or "0" ? "0" : time.Groups[1].Value.TrimStart('0'));
        return string.Format(CultureInfo.InvariantCulture, time.Groups[2].Value == "00" ? profile.FullHour : profile.HourAndMinutes, hour, Number(time.Groups[2].Value));
    }

    private string Minus(Match number) => number.Groups[1].Success ? $"{profile.Minus} " : "";

    private string Percent(string amount) => profile.IsPercentFirst ? $"{profile.Percent} {Amount(amount)}" : $"{Amount(amount)} {profile.Percent}";

    private string Measure(string amount, string unit) =>
        $"{(amount == "1" && profile.OneBeforeUnit.Length > 0 ? profile.OneBeforeUnit : Amount(amount))} {(amount != "1" && _unitPlurals.TryGetValue(unit, out var plural) ? plural : _units[unit])}";

    private string Number(string digits) => Year().IsMatch(digits) ? profile.Numbers.Year(digits) : profile.Numbers.Cardinal(digits);

    private string Amount(string written)
    {
        var plain = Grouped().IsMatch(written) ? written.Replace(".", "", StringComparison.Ordinal) : written;
        var parts = plain.Split(',', '.');
        return parts.Length == 1 && plain == written
            ? Number(plain)
            : string.Join(plain.Contains(',', StringComparison.Ordinal) ? $" {profile.DecimalComma} " : $" {profile.DecimalPoint} ", parts.Select(profile.Numbers.Cardinal));
    }

    private bool IsSpelled(string word) =>
        word.Length <= MaxSpelledLength && word.All(_letterNames.ContainsKey)
        && (word.Length <= MaxSpelledWithVowels || !word.Any(c => profile.Vowels.Contains(c, StringComparison.Ordinal)));

    [GeneratedRegex(@"(?:https?://|www\.)\S+")]
    private static partial Regex WebAddress();

    [GeneratedRegex(@"(?<=\p{L})[-–]?(?=\d)|(?<=\d)(?=\p{Lu}(?!\p{Lu}|\b))")]
    private static partial Regex LetterAndDigit();

    [GeneratedRegex(@"(?<!\d)(\d{1,2})[./](\d{1,2})[./](\d{4})(?!\d)")]
    private static partial Regex Date();

    [GeneratedRegex(@"(?<!\d)([01]?\d|2[0-3]):([0-5]\d)(?!\d)")]
    private static partial Regex Time();

    [GeneratedRegex(@"([%₺$€£])\s?(\d+(?:[.,]\d+)*)")]
    private static partial Regex Leading();

    [GeneratedRegex(@"((?<![\w.,)])[-−])?(?<![\w.,])(\d+(?:[.,]\d+)*)\s?(₺|\$|€|£|%|°C|°|km/(?:sa?|h|t)|(?:TL|USD|EUR|kg|gr?|mg|km|cm|mm|ml|m|lt|L|l|dk|sn|kr|GB|MB)(?!\p{L}))")]
    private static partial Regex Trailing();

    [GeneratedRegex(@"(?<![\w/.,])(\d{1,3})/(\d{1,3})(?![\w/])")]
    private static partial Regex Fraction();

    [GeneratedRegex(@"(?<![\w.,-])(\d+(?:[.,]\d+)*)\s?[-–]\s?(?=\d+(?:[.,]\d+)*(?![\d-]))")]
    private static partial Regex Range();

    [GeneratedRegex(@"(?<![\w.,])(\d{1,4})\.?[ºª]")]
    private static partial Regex OrdinalSign();

    [GeneratedRegex(@"(?<![\w.,])(\d{1,3})\.(?=\s+\p{L})")]
    private static partial Regex OrdinalDot();

    [GeneratedRegex(@"((?<![\w.,)])[-−])?(\d+(?:[.,]\d+)*)")]
    private static partial Regex AnyNumber();

    [GeneratedRegex(@"\b(\p{L}{1,5})\.")]
    private static partial Regex Abbreviation();

    [GeneratedRegex(@"(?<!\p{L})\p{Lu}{2,}(?!\p{L})")]
    private static partial Regex Acronym();

    [GeneratedRegex(@"^\d{1,3}(?:\.\d{3})+(?:,\d+)?$")]
    private static partial Regex Grouped();

    [GeneratedRegex(@"^(?:1[1-9]|20)\d\d$")]
    private static partial Regex Year();
}
