namespace LocalTranslate.Engines.Voices;

internal sealed class FrenchNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        zéro un deux trois quatre cinq six sept huit neuf dix onze douze treize quatorze quinze seize dix-sept dix-huit dix-neuf
        """);

    private static readonly string[] Tens = ["", "", "vingt", "trente", "quarante", "cinquante", "soixante"];

    public override string Ordinal(string digits) => digits == "1" ? "premier" : Cardinal(digits);

    protected override string Cardinal(long number) => number switch
    {
        < 20 => Small[number],
        < 70 => Join(Tens[number / 10] + (number % 10 == 1 ? " et" : ""), Rest(number % 10)),
        71 => "soixante et onze",
        < 80 => $"soixante {Cardinal(number - 60)}",
        80 => "quatre-vingts",
        < 100 => $"quatre-vingt {Cardinal(number - 80)}",
        < 200 => Join("cent", Rest(number % 100)),
        < 1_000 => Join($"{Small[number / 100]} cent", Rest(number % 100)),
        < 2_000 => Join("mille", Rest(number % 1_000)),
        < 1_000_000 => Join($"{Cardinal(number / 1_000)} mille", Rest(number % 1_000)),
        < 1_000_000_000 => Join($"{Cardinal(number / 1_000_000)} million{(number < 2_000_000 ? "" : "s")}", Rest(number % 1_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000_000)} milliard{(number < 2_000_000_000 ? "" : "s")}", Rest(number % 1_000_000_000)),
    };
}
