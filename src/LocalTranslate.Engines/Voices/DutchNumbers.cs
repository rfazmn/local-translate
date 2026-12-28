namespace LocalTranslate.Engines.Voices;

internal sealed class DutchNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        nul een twee drie vier vijf zes zeven acht negen tien elf twaalf dertien veertien vijftien zestien zeventien achttien negentien
        """);

    private static readonly string[] Tens = ["", "", "twintig", "dertig", "veertig", "vijftig", "zestig", "zeventig", "tachtig", "negentig"];

    private static readonly string[] Ordinals = Words("""
        nulde eerste tweede derde vierde vijfde zesde zevende achtste negende tiende elfde twaalfde dertiende veertiende vijftiende zestiende zeventiende
        achttiende negentiende
        """);

    public override string Ordinal(string digits) =>
        Pick(Ordinals, digits) ?? (Cardinal(digits) is var words && words.EndsWith("ig", StringComparison.Ordinal) ? words + "ste" : words);

    public override string Year(string digits)
    {
        var number = int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        return number < 2_000 ? Join(Small[number / 100], number % 100 == 0 ? "honderd" : Rest(number % 100)) : Cardinal(number);
    }

    protected override string Cardinal(long number) => number switch
    {
        1 => "één",
        < 20 => Small[number],
        < 100 => number % 10 == 0 ? Tens[number / 10] : $"{Small[number % 10]} en {Tens[number / 10]}",
        < 200 => Join("honderd", Rest(number % 100)),
        < 1_000 => Join($"{Small[number / 100]} honderd", Rest(number % 100)),
        < 2_000 => Join("duizend", Rest(number % 1_000)),
        < 1_000_000 => Join($"{Cardinal(number / 1_000)} duizend", Rest(number % 1_000)),
        < 1_000_000_000 => Join($"{Cardinal(number / 1_000_000)} miljoen", Rest(number % 1_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000_000)} miljard", Rest(number % 1_000_000_000)),
    };
}
