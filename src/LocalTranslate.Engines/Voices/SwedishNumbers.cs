namespace LocalTranslate.Engines.Voices;

internal sealed class SwedishNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        noll ett två tre fyra fem sex sju åtta nio tio elva tolv tretton fjorton femton sexton sjutton arton nitton
        """);

    private static readonly string[] Tens = ["", "", "tjugo", "trettio", "fyrtio", "femtio", "sextio", "sjuttio", "åttio", "nittio"];

    private static readonly string[] Ordinals = Words("""
        nollte första andra tredje fjärde femte sjätte sjunde åttonde nionde tionde elfte tolfte trettonde fjortonde femtonde sextonde sjuttonde
        artonde nittonde tjugonde
        """);

    public override string Ordinal(string digits)
    {
        if (Pick(Ordinals, digits) is { } small)
        {
            return small;
        }

        var words = Cardinal(digits);
        var last = words.LastIndexOf(' ') + 1;
        return Array.IndexOf(Small, words[last..]) is >= 0 and var number ? words[..last] + Ordinals[number]
            : words.EndsWith("tio", StringComparison.Ordinal) ? words + "nde"
            : words;
    }

    public override string Year(string digits)
    {
        var number = int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        return number < 2_000 ? Join($"{Small[number / 100]} hundra", Rest(number % 100)) : Cardinal(number);
    }

    protected override string Cardinal(long number) => number switch
    {
        < 20 => Small[number],
        < 100 => Join(Tens[number / 10], Rest(number % 10)),
        < 1_000 => Join($"{Small[number / 100]} hundra", Rest(number % 100)),
        < 1_000_000 => Join($"{Cardinal(number / 1_000)} tusen", Rest(number % 1_000)),
        < 2_000_000 => Join("en miljon", Rest(number % 1_000_000)),
        < 1_000_000_000 => Join($"{Cardinal(number / 1_000_000)} miljoner", Rest(number % 1_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000_000)} miljarder", Rest(number % 1_000_000_000)),
    };
}
