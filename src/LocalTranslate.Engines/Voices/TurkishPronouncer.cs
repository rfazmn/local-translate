using System.Text;

namespace LocalTranslate.Engines.Voices;

internal sealed class TurkishPronouncer() : WordPronouncer(Profile, "abcçdefgğhıijklmnoöpqrsştuüvwxyz")
{
    private const string Vowels = "aeıioöuü";
    private const string OpenSounds = "aeɯioœuy";
    private const string ClosedSounds = "aɛɯɪɔœʊø";
    private const string FrontVowels = "eiöü";
    private const char SoftG = 'ğ';
    private const char Long = 'ː';
    private const char Stress = 'ˈ';

    private static readonly Dictionary<char, string> Consonants = WordTable.ParseLetters("""
        b=b c=ʤ ç=ʧ d=d f=f g=ɡ h=h j=ʒ k=k l=l m=m n=n p=p q=k r=r s=s ş=ʃ t=t v=v w=v x=ks y=j z=z
        """);

    private static readonly HashSet<string> Unstressed = new(StringComparer.Ordinal) { "bir", "mi", "mı", "mu", "mü", "de", "da", "ki", "ve", "ya", "ile" };

    private static readonly HashSet<string> StressedAtTheStart = new(StringComparer.Ordinal)
    {
        "merhaba", "türkiye", "ankara", "izmir", "ama", "lütfen", "şimdi", "sonra", "nasıl", "neden", "belki", "çünkü", "ancak", "hangi",
        "anne", "radyo", "yalnız", "sekiz", "dokuz", "yalnızca", "ayrıca", "hayır", "evet",
    };

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new TurkishNumbers(),
        DecimalComma = "virgül",
        DecimalPoint = "nokta",
        Minus = "eksi",
        Percent = "yüzde",
        IsPercentFirst = true,
        Fraction = "bölü",
        And = "ve",
        Plus = "artı",
        EqualTo = "eşittir",
        At = "et",
        Link = "bağlantı",
        HasOrdinalDots = true,
        Months = "ocak şubat mart nisan mayıs haziran temmuz ağustos eylül ekim kasım aralık",
        Abbreviations = """
            dr=doktor prof=profesör doç=doçent av=avukat sn=sayın vb=ve_benzeri vs=vesaire örn=örneğin bkz=bakınız cad=caddesi
            sok=sokak mah=mahallesi yy=yüzyıl tel=telefon
            """,
        Units = """
            ₺=lira TL=lira $=dolar USD=dolar €=avro EUR=avro £=sterlin kg=kilogram g=gram gr=gram mg=miligram km=kilometre m=metre
            cm=santimetre mm=milimetre lt=litre L=litre ml=mililitre dk=dakika sn=saniye GB=gigabayt MB=megabayt °C=derece °=derece
            km/s=kilometre_saat km/sa=kilometre_saat
            """,
        LetterNames = """
            A=a B=be C=ce Ç=çe D=de E=e F=fe G=ge H=he I=ı İ=i J=je K=ke L=le M=me N=ne O=o Ö=ö P=pe Q=kü R=re S=se Ş=şe T=te U=u Ü=ü
            V=ve W=dabılyu X=iks Y=ye Z=ze
            """,
        Vowels = "AEIİOÖUÜ",
    };

    protected override string ToLower(string word) => word.Replace('İ', 'i').Replace('I', 'ı').ToLowerInvariant();

    protected override string PronounceWord(string word)
    {
        var stressed = FindStressedVowel(word);
        var result = new StringBuilder();
        for (var i = 0; i < word.Length; i++)
        {
            var c = word[i];
            if (c == SoftG)
            {
                i += AppendSoftG(result, word, i, stressed);
            }
            else if (IsVowel(c))
            {
                result.Append(i == stressed ? Stress : "").Append(Sound(word, i));
            }
            else if (c is 'k' or 't' && i > 0 && word[i - 1] == c)
            {
                result.Append(Long);
            }
            else
            {
                result.Append(Sound(word, i));
            }
        }

        return result.ToString();
    }

    private static int AppendSoftG(StringBuilder result, string word, int index, int stressed)
    {
        var previous = index > 0 ? word[index - 1] : ' ';
        var next = index + 1 < word.Length ? word[index + 1] : ' ';
        if (previous is 'e' or 'i' && (next is 'e' or 'i' || (previous == 'e' && !IsVowel(next) && next != ' ')))
        {
            result.Append('j');
            return 0;
        }

        if (!IsVowel(previous))
        {
            return 0;
        }

        if (previous == 'ı' && next == 'ı')
        {
            result.Append(ClosedSounds[Vowels.IndexOf(previous, StringComparison.Ordinal)]);
            return 0;
        }

        result.Append(Long);
        if (next != previous)
        {
            return 0;
        }

        if (index + 1 == stressed)
        {
            result.Insert(result.Length - 2, Stress);
        }

        return 1;
    }

    private static string Sound(string word, int index)
    {
        var c = word[index];
        var next = index + 1 < word.Length ? word[index + 1] : ' ';
        if (Vowels.IndexOf(c, StringComparison.Ordinal) is >= 0 and var vowel)
        {
            var isOpen = index + 1 < word.Length && (IsVowel(next) || next == SoftG || (index + 2 < word.Length && IsVowel(word[index + 2]))
                || (next is 'k' or 't' && index + 2 < word.Length && word[index + 2] == next));
            return c == 'e' && !isOpen && (next is 'l' or 'm' or 'n') ? "æ" : (isOpen ? OpenSounds : ClosedSounds)[vowel].ToString();
        }

        return c switch
        {
            'g' when FrontVowels.Contains(next, StringComparison.Ordinal) => "ɟ",
            'r' when index > 0 && IsVowel(word[index - 1]) && IsVowel(next) => "ɾ",
            _ => Consonants[c],
        };
    }

    private static int FindStressedVowel(string word)
    {
        var vowels = Enumerable.Range(0, word.Length).Where(i => IsVowel(word[i])).ToArray();
        if (vowels.Length == 0 || Unstressed.Contains(word))
        {
            return -1;
        }

        if (StressedAtTheStart.Contains(word))
        {
            return vowels[0];
        }

        if (word.StartsWith("istanbul", StringComparison.Ordinal))
        {
            return vowels[1];
        }

        var progressive = word.LastIndexOf("yor", StringComparison.Ordinal);
        return progressive > 0 && IsVowel(word[progressive - 1]) ? progressive - 1 : vowels[^1];
    }

    private static bool IsVowel(char c) => Vowels.Contains(c, StringComparison.Ordinal);
}
