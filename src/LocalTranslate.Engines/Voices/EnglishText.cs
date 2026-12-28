using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal static partial class EnglishText
{
    private const string MonthNames = "January|February|March|April|May|June|July|August|September|October|November|December";

    private static readonly string[] Months = MonthNames.Split('|');

    private static readonly Dictionary<string, string> Abbreviations = WordTable.Parse("""
        mr=Mister mrs=Missus ms=Miss dr=Doctor prof=Professor st=Saint vs=versus etc=etcetera approx=approximately dept=department
        ext=extension fig=figure inc=incorporated ltd=limited jr=junior sr=senior
        """, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> Units = WordTable.Parse("""
        $=dollar €=euro £=pound ₺=lira TL=lira %=percent kg=kilogram g=gram km=kilometer m=meter cm=centimeter mm=millimeter
        ml=milliliter L=liter GB=gigabyte MB=megabyte mph=mile_per_hour km/h=kilometer_per_hour °C=degree_Celsius
        °F=degree_Fahrenheit °=degree
        """);

    private static readonly Dictionary<string, string> UnitPlurals = WordTable.Parse("""
        $=dollars €=euros £=pounds ₺=lira TL=lira %=percent kg=kilograms g=grams km=kilometers m=meters cm=centimeters
        mm=millimeters ml=milliliters L=liters GB=gigabytes MB=megabytes mph=miles_per_hour km/h=kilometers_per_hour
        °C=degrees_Celsius °F=degrees_Fahrenheit °=degrees
        """);

    private static readonly Dictionary<string, string> Fractions = WordTable.Parse("""
        1/2=one_half 1/3=one_third 2/3=two_thirds 1/4=one_quarter 3/4=three_quarters
        """);

    public static string Spell(string text)
    {
        var spoken = text.Replace('’', '\'').Replace('‘', '\'');
        spoken = WebAddress().Replace(spoken, " link ");
        spoken = IsoDate().Replace(spoken, m => Date(m.Groups[2].Value, m.Groups[3].Value, m.Groups[1].Value) ?? m.Value);
        spoken = MonthAndDay().Replace(spoken, m => $"{m.Groups[1].Value} {EnglishNumbers.Ordinal(m.Groups[2].Value)}");
        spoken = Time().Replace(spoken, SpellTime);
        spoken = Hour().Replace(spoken, m => $"{EnglishNumbers.Cardinal(m.Groups[1].Value)} {HalfDay(m.Groups[2].Value)}");
        spoken = Leading().Replace(spoken, m => SpellMoney(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value));
        spoken = Trailing().Replace(spoken, m => Minus(m) + Amount(m.Groups[2].Value, m.Groups[3].Value));
        spoken = Fraction().Replace(spoken, m => Fractions.GetValueOrDefault(m.Value, m.Value));
        spoken = OrdinalNumber().Replace(spoken, m => EnglishNumbers.Ordinal(m.Groups[1].Value));
        spoken = Decade().Replace(spoken, m => Plural(EnglishNumbers.Year(m.Groups[1].Value)));
        spoken = Range().Replace(spoken, "$1 to $2");
        spoken = LetterAndDigit().Replace(spoken, " ");
        spoken = AnyNumber().Replace(spoken, m => Minus(m) + Number(m.Groups[2].Value));
        spoken = Abbreviation().Replace(spoken, m => Abbreviations.TryGetValue(m.Groups[1].Value, out var full) ? full : m.Value);
        return spoken.Replace("e.g.", "for example", StringComparison.OrdinalIgnoreCase).Replace("i.e.", "that is", StringComparison.OrdinalIgnoreCase)
            .Replace("&", " and ", StringComparison.Ordinal).Replace("+", " plus ", StringComparison.Ordinal)
            .Replace("=", " equals ", StringComparison.Ordinal).Replace("@", " at ", StringComparison.Ordinal)
            .Replace(" - ", " — ", StringComparison.Ordinal).Replace(" – ", " — ", StringComparison.Ordinal);
    }

    private static string Minus(Match number) => number.Groups[1].Success ? "minus " : "";

    private static string? Date(string month, string day, string year) =>
        int.Parse(month, CultureInfo.InvariantCulture) is >= 1 and <= 12 and var number
            ? $"{Months[number - 1]} {EnglishNumbers.Ordinal(day.TrimStart('0'))}, {Number(year)}"
            : null;

    private static string SpellTime(Match time)
    {
        var hour = time.Groups[1].Value.TrimStart('0') is { Length: > 0 } digits ? EnglishNumbers.Cardinal(digits) : "zero";
        var minutes = time.Groups[2].Value;
        var end = time.Groups[3].Success ? " " + HalfDay(time.Groups[3].Value) : "";
        return hour + (minutes[0], end) switch
        {
            _ when minutes == "00" => end.Length > 0 ? end : " o'clock",
            ('0', _) => $" oh {EnglishNumbers.Cardinal(minutes[1..])}{end}",
            _ => $" {EnglishNumbers.Cardinal(minutes)}{end}",
        };
    }

    private static string HalfDay(string written) => char.ToUpperInvariant(written[0]) == 'A' ? "AM" : "PM";

    private static string SpellMoney(string sign, string amount, string scale)
    {
        if (scale.Length > 0)
        {
            return $"{Number(amount)}{scale} {UnitPlurals[sign]}";
        }

        var parts = amount.Split('.');
        return parts.Length == 2 && parts[1].Length == 2 && parts[1] != "00" && sign is "$" or "€"
            ? $"{Amount(parts[0], sign)} and {Number(parts[1].TrimStart('0'))} {(parts[1] == "01" ? "cent" : "cents")}"
            : Amount(amount, sign);
    }

    private static string Amount(string number, string unit) => $"{Number(number)} {(number == "1" ? Units[unit] : UnitPlurals[unit])}";

    private static string Number(string written)
    {
        if (Year().IsMatch(written))
        {
            return EnglishNumbers.Year(written);
        }

        var parts = written.Replace(",", "", StringComparison.Ordinal).Split('.');
        return string.Join(" point ", parts.Select((p, i) => i == 0 ? EnglishNumbers.Cardinal(p) : string.Join(' ', p.Select(d => EnglishNumbers.Cardinal(d.ToString())))));
    }

    private static string Plural(string words) => words.EndsWith('y') ? words[..^1] + "ies" : words + "s";

    [GeneratedRegex(@"(?:https?://|www\.)\S+")]
    private static partial Regex WebAddress();

    [GeneratedRegex(@"\b(\d{4})-(\d{1,2})-(\d{1,2})\b")]
    private static partial Regex IsoDate();

    [GeneratedRegex($@"\b({MonthNames})\s+(\d{{1,2}})\b(?!:)")]
    private static partial Regex MonthAndDay();

    [GeneratedRegex(@"\b([01]?\d|2[0-3]):([0-5]\d)(?!\d)(?:\s?([AaPp])\.?[Mm]\b\.?)?")]
    private static partial Regex Time();

    [GeneratedRegex(@"\b(1[0-2]|[1-9])\s?([AaPp])\.?[Mm]\b\.?")]
    private static partial Regex Hour();

    [GeneratedRegex(@"([$€£₺])\s?(\d+(?:,\d{3})*(?:\.\d+)?)(\s(?:hundred|thousand|million|billion|trillion)\b)?")]
    private static partial Regex Leading();

    [GeneratedRegex(@"((?<![\w.,)])[-−])?(?<![\w.,])(\d+(?:,\d{3})*(?:\.\d+)?)\s?([$€£₺%]|°[CF]?|km/h|(?:TL|kg|g|km|cm|mm|ml|mph|m|L|GB|MB)\b)")]
    private static partial Regex Trailing();

    [GeneratedRegex(@"(?<![\d/.])[1-3]/[2-4](?![\d/])")]
    private static partial Regex Fraction();

    [GeneratedRegex(@"\b(\d+)(?:st|nd|rd|th)\b")]
    private static partial Regex OrdinalNumber();

    [GeneratedRegex(@"\b(1\d\d0|20\d0)'?s\b")]
    private static partial Regex Decade();

    [GeneratedRegex(@"(?<![\w.,-])(\d+)\s?[-–]\s?(\d+)(?![\w-])")]
    private static partial Regex Range();

    [GeneratedRegex(@"(?<=\p{L})[-–]?(?=\d)|(?<=\d)(?=\p{L})")]
    private static partial Regex LetterAndDigit();

    [GeneratedRegex(@"((?<![\w.,)])[-−])?(\d+(?:,\d{3})*(?:\.\d+)*)")]
    private static partial Regex AnyNumber();

    [GeneratedRegex(@"^(?:1[1-9]|20)\d\d$")]
    private static partial Regex Year();

    [GeneratedRegex(@"\b(\p{L}{2,6})\.")]
    private static partial Regex Abbreviation();
}
