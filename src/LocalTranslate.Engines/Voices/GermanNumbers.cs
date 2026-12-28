namespace LocalTranslate.Engines.Voices;

internal sealed class GermanNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        null eins zwei drei vier fünf sechs sieben acht neun zehn elf zwölf dreizehn vierzehn fünfzehn sechzehn siebzehn achtzehn neunzehn
        """);

    private static readonly string[] Tens = ["", "", "zwanzig", "dreißig", "vierzig", "fünfzig", "sechzig", "siebzig", "achtzig", "neunzig"];
    private static readonly string[] Ordinals = ["", "erste", "zweite", "dritte", "vierte", "fünfte", "sechste", "siebte", "achte"];

    public override string Ordinal(string digits)
    {
        var words = Cardinal(digits);
        var start = words.LastIndexOf(' ') + 1;
        var small = Array.IndexOf(Small, words[start..]);
        return words[..start] + (small > 0 && small < Ordinals.Length ? Ordinals[small] : words[start..] + (words.EndsWith("zig", StringComparison.Ordinal)
            || words.EndsWith("hundert", StringComparison.Ordinal) || words.EndsWith("tausend", StringComparison.Ordinal) ? "ste" : "te"));
    }

    public override string Year(string digits)
    {
        var number = int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        return number < 2_000 ? Join($"{Small[number / 100]} hundert", Rest(number % 100)) : Cardinal(number);
    }

    protected override string Cardinal(long number) => number switch
    {
        < 20 => Small[number],
        < 100 => number % 10 == 0 ? Tens[number / 10] : $"{One(number % 10)} und {Tens[number / 10]}",
        < 1_000 => Join($"{One(number / 100)} hundert", Rest(number % 100)),
        < 1_000_000 => Join($"{(number < 2_000 ? "ein" : Cardinal(number / 1_000))} tausend", Rest(number % 1_000)),
        < 2_000_000 => Join("eine Million", Rest(number % 1_000_000)),
        < 1_000_000_000 => Join($"{Cardinal(number / 1_000_000)} Millionen", Rest(number % 1_000_000)),
        < 2_000_000_000 => Join("eine Milliarde", Rest(number % 1_000_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000_000)} Milliarden", Rest(number % 1_000_000_000)),
    };

    private static string One(long number) => number == 1 ? "ein" : Small[number];
}
