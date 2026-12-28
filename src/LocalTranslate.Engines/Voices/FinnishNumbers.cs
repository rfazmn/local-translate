namespace LocalTranslate.Engines.Voices;

internal sealed class FinnishNumbers : NumberWords
{
    private static readonly string[] Small = Words("nolla yksi kaksi kolme neljä viisi kuusi seitsemän kahdeksan yhdeksän kymmenen");

    private static readonly string[] Ordinals =
        ["", "ensimmäinen", "toinen", "kolmas", "neljäs", "viides", "kuudes", "seitsemäs", "kahdeksas", "yhdeksäs", "kymmenes"];

    public override string Ordinal(string digits) => Pick(Ordinals, digits) ?? Cardinal(digits);

    protected override string Cardinal(long number) => number switch
    {
        <= 10 => Small[number],
        < 20 => $"{Small[number - 10]}toista",
        < 100 => Join($"{Small[number / 10]}kymmentä", Rest(number % 10)),
        < 200 => Join("sata", Rest(number % 100)),
        < 1_000 => Join($"{Small[number / 100]}sataa", Rest(number % 100)),
        < 2_000 => Join("tuhat", Rest(number % 1_000)),
        < 1_000_000 => Join($"{Cardinal(number / 1_000)} tuhatta", Rest(number % 1_000)),
        < 2_000_000 => Join("miljoona", Rest(number % 1_000_000)),
        _ => Join($"{Cardinal(number / 1_000_000)} miljoonaa", Rest(number % 1_000_000)),
    };
}
