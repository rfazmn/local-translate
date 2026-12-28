namespace LocalTranslate.Engines.Voices;

internal sealed class SpanishNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciséis diecisiete dieciocho diecinueve veinte
        veintiuno veintidós veintitrés veinticuatro veinticinco veintiséis veintisiete veintiocho veintinueve
        """);

    private static readonly string[] Tens = ["", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];

    private static readonly string[] Hundreds =
        ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos"];

    private static readonly string[] Ordinals = ["", "primero", "segundo", "tercero", "cuarto", "quinto", "sexto", "séptimo", "octavo", "noveno", "décimo"];

    public override string Ordinal(string digits) => Pick(Ordinals, digits) ?? Cardinal(digits);

    protected override string Cardinal(long number) => number switch
    {
        < 30 => Small[number],
        < 100 => number % 10 == 0 ? Tens[number / 10] : $"{Tens[number / 10]} y {Small[number % 10]}",
        100 => "cien",
        < 1_000 => Join(Hundreds[number / 100], Rest(number % 100)),
        < 2_000 => Join("mil", Rest(number % 1_000)),
        < 1_000_000 => Join($"{BeforeNoun(number / 1_000)} mil", Rest(number % 1_000)),
        < 2_000_000 => Join("un millón", Rest(number % 1_000_000)),
        _ => Join($"{BeforeNoun(number / 1_000_000)} millones", Rest(number % 1_000_000)),
    };

    private string BeforeNoun(long number)
    {
        var words = Cardinal(number);
        return words.EndsWith("veintiuno", StringComparison.Ordinal) ? words[..^3] + "ún" : words.EndsWith("uno", StringComparison.Ordinal) ? words[..^1] : words;
    }
}
