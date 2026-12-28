using System.Globalization;

namespace LocalTranslate.Engines.Voices;

internal abstract class NumberWords : INumberWords
{
    private const int MaxDigits = 15;

    public string Cardinal(string digits) =>
        digits.Length > MaxDigits || (digits.Length > 1 && digits[0] == '0')
            ? string.Join(' ', digits.Select(d => Cardinal(d - '0')))
            : Cardinal(long.Parse(digits, CultureInfo.InvariantCulture));

    public virtual string Ordinal(string digits) => Cardinal(digits);

    public virtual string Year(string digits) => Cardinal(digits);

    protected abstract string Cardinal(long number);

    protected static string[] Words(string words) => words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    protected static string? Pick(string[] words, string digits) =>
        int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 && number < words.Length ? words[number] : null;

    protected static string Join(string words, string rest) => rest.Length == 0 ? words : $"{words} {rest}";

    protected string Rest(long number) => number == 0 ? "" : Cardinal(number);
}
