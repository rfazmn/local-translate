using System.Globalization;

namespace LocalTranslate.Engines.Voices;

internal static class EnglishNumbers
{
    private const int MaxDigits = 15;

    private static readonly string[] Small =
    [
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen",
        "fifteen", "sixteen", "seventeen", "eighteen", "nineteen",
    ];

    private static readonly string[] Tens = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

    private static readonly (long Value, string Name)[] Scales =
        [(1_000_000_000_000, "trillion"), (1_000_000_000, "billion"), (1_000_000, "million"), (1_000, "thousand"), (100, "hundred")];

    private static readonly Dictionary<string, string> Ordinals = WordTable.Parse("""
        one=first two=second three=third five=fifth eight=eighth nine=ninth twelve=twelfth
        """);

    public static string Cardinal(string digits) =>
        digits.Length > MaxDigits || (digits.Length > 1 && digits[0] == '0')
            ? string.Join(' ', digits.Select(d => Small[d - '0']))
            : Cardinal(long.Parse(digits, CultureInfo.InvariantCulture));

    public static string Ordinal(string digits)
    {
        var words = Cardinal(digits);
        var start = words.LastIndexOf(' ') + 1;
        var last = words[start..];
        return words[..start] + (Ordinals.TryGetValue(last, out var ordinal) ? ordinal : last.EndsWith('y') ? last[..^1] + "ieth" : last + "th");
    }

    public static string Year(string digits)
    {
        var (century, rest) = Math.DivRem(int.Parse(digits, CultureInfo.InvariantCulture), 100);
        if (century % 10 == 0 && rest < 10)
        {
            return Cardinal(century * 100L + rest);
        }

        return rest switch
        {
            0 => $"{Cardinal(century)} hundred",
            < 10 => $"{Cardinal(century)} oh {Small[rest]}",
            _ => $"{Cardinal(century)} {Cardinal(rest)}",
        };
    }

    private static string Cardinal(long number)
    {
        if (number < Small.Length)
        {
            return Small[number];
        }

        if (number < 100)
        {
            return Join(Tens[number / 10], number % 10);
        }

        var (value, name) = Scales.First(s => number >= s.Value);
        return Join($"{Cardinal(number / value)} {name}", number % value);
    }

    private static string Join(string words, long rest) => rest == 0 ? words : $"{words} {Cardinal(rest)}";
}
