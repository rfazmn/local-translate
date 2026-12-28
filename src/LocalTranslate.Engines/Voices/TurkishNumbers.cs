namespace LocalTranslate.Engines.Voices;

internal sealed class TurkishNumbers : NumberWords
{
    private static readonly string[] Ones = ["sıfır", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly (long Value, string Name)[] Scales =
        [(1_000_000_000_000, "trilyon"), (1_000_000_000, "milyar"), (1_000_000, "milyon"), (1_000, "bin"), (100, "yüz")];

    private static readonly Dictionary<string, string> OrdinalEndings = WordTable.Parse("""
        sıfır=ıncı bir=inci iki=nci üç=üncü beş=inci altı=ncı yedi=nci sekiz=inci dokuz=uncu on=uncu yirmi=nci otuz=uncu kırk=ıncı
        elli=nci altmış=ıncı yetmiş=inci seksen=inci doksan=ıncı yüz=üncü bin=inci milyon=uncu milyar=ıncı trilyon=uncu
        """);

    public override string Ordinal(string digits)
    {
        var words = Cardinal(digits);
        var last = words[(words.LastIndexOf(' ') + 1)..];
        return last == "dört" ? words[..^1] + "düncü" : words + OrdinalEndings[last];
    }

    protected override string Cardinal(long number)
    {
        if (number < 10)
        {
            return Ones[number];
        }

        if (number < 100)
        {
            return Join(Tens[number / 10], Rest(number % 10));
        }

        var (value, name) = Scales.First(s => number >= s.Value);
        var count = number / value;
        return Join(count == 1 && value <= 1_000 ? name : $"{Cardinal(count)} {name}", Rest(number % value));
    }
}
