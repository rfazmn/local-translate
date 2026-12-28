namespace LocalTranslate.Engines.Voices;

internal sealed class PortugueseNumbers : NumberWords
{
    private static readonly string[] Small = Words("""
        zero um dois três quatro cinco seis sete oito nove dez onze doze treze catorze quinze dezesseis dezessete dezoito dezenove
        """);

    private static readonly string[] Tens = ["", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"];

    private static readonly string[] Hundreds =
        ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"];

    private static readonly string[] Ordinals = ["", "primeiro", "segundo", "terceiro", "quarto", "quinto", "sexto", "sétimo", "oitavo", "nono", "décimo"];

    public override string Ordinal(string digits) => Pick(Ordinals, digits) ?? Cardinal(digits);

    protected override string Cardinal(long number) => number switch
    {
        < 20 => Small[number],
        < 100 => And(Tens[number / 10], number % 10),
        100 => "cem",
        < 1_000 => And(Hundreds[number / 100], number % 100),
        < 2_000 => Continue("mil", number % 1_000),
        < 1_000_000 => Continue($"{Cardinal(number / 1_000)} mil", number % 1_000),
        < 2_000_000 => Join("um milhão", Rest(number % 1_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000)} milhões", Rest(number % 1_000_000)),
    };

    private string And(string words, long rest) => rest == 0 ? words : $"{words} e {Cardinal(rest)}";

    private string Continue(string words, long rest) => rest is < 100 || rest % 100 == 0 ? And(words, rest) : Join(words, Rest(rest));
}
