namespace LocalTranslate.Engines.Voices;

internal sealed class ItalianNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        zero uno due tre quattro cinque sei sette otto nove dieci undici dodici tredici quattordici quindici sedici diciassette diciotto diciannove
        """);

    private static readonly string[] Tens = ["", "", "venti", "trenta", "quaranta", "cinquanta", "sessanta", "settanta", "ottanta", "novanta"];
    private static readonly string[] Ordinals = ["", "primo", "secondo", "terzo", "quarto", "quinto", "sesto", "settimo", "ottavo", "nono", "decimo"];

    public override string Ordinal(string digits) => Pick(Ordinals, digits) ?? Cardinal(digits);

    protected override string Cardinal(long number) => number switch
    {
        < 20 => Small[number],
        < 100 => number % 10 is 1 or 8 ? Tens[number / 10][..^1] + Small[number % 10] : Join(Tens[number / 10], Rest(number % 10)),
        < 200 => Join("cento", Rest(number % 100)),
        < 1_000 => Join($"{Small[number / 100]} cento", Rest(number % 100)),
        < 2_000 => Join("mille", Rest(number % 1_000)),
        < 1_000_000 => Join($"{Cardinal(number / 1_000)} mila", Rest(number % 1_000)),
        < 2_000_000 => Join("un milione", Rest(number % 1_000_000)),
        < 1_000_000_000 => Join($"{Cardinal(number / 1_000_000)} milioni", Rest(number % 1_000_000)),
        < 2_000_000_000 => Join("un miliardo", Rest(number % 1_000_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000_000)} miliardi", Rest(number % 1_000_000_000)),
    };
}
