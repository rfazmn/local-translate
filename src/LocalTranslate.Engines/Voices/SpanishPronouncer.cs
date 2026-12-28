using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class SpanishPronouncer() : RulePronouncer(Profile, Rules)
{
    private const string Accents = "áéíóú";
    private const string AdverbEnding = "mente";

    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnñopqrstuvwxyzáéíóúü",
        vowels: "aeiouáéíóúü",
        rules: """
            ch=ʧ ll=ʎ ñ=ɲ qu(?=[ˈˌ]?[eiéí])=k q=k gu(?=[ˈˌ]?[eiéí])=ɡ gü=ɡw g(?=[ˈˌ]?[eiéí])=x j=x c(?=[ˈˌ]?[eiéí])=θ zz=ʦ z=θ c=k rr=r ^r=r (?<=[nls])r=r r=ɾ
            ^h= h= v=b w=w x=ks ph=f
            [aá][iy](?!V)=I e[iy](?!V)=A éi=ei [oó][iy](?!V)=oɪ (?<=u)y$=j [aá]u=W [eé]u=eʊ
            i(?=V)=j u(?=V)=w y(?=V)=ʝ y=i
            [eé](?=n[^aeiouáéíóú])(?<=ˈ[eé])=ɛ n(?=[gxj])=ŋ á=a é=e í=i ó=o ú=u ü=u n(?=[ˈˌ]?[bpvm])=m g=ɡ
            a=a b=b d=d e=e f=f i=i k=k l=l m=m n=n o=o p=p s=s t=t u=u
            """,
        unstressed: """
            el la los las lo le les me te se nos os mi mis tu tus su sus de del al a en con por para sin y e o u que si quien
            """,
        weaklyStressed: """
            cuando hasta sobre porque mientras cuanto desde donde nuestra nuestro nuestras nuestros vuestra vuestro aunque entre hacia bajo ante para como pero vuestras vuestros adonde
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new SpanishNumbers(),
        DecimalComma = "coma",
        DecimalPoint = "punto",
        Minus = "menos",
        Percent = "por ciento",
        Range = "a",
        Fraction = "partido por",
        And = "y",
        Plus = "más",
        EqualTo = "igual a",
        At = "arroba",
        Link = "enlace",
        Date = "{0} de {1} de {2}",
        HourAndMinutes = "{0} y {1}",
        Months = "enero febrero marzo abril mayo junio julio agosto septiembre octubre noviembre diciembre",
        Abbreviations = """
            sr=señor sra=señora srta=señorita dr=doctor dra=doctora prof=profesor ud=usted uds=ustedes etc=etcétera pág=página tel=teléfono
            núm=número
            """,
        Units = """
            ₺=lira TL=lira $=dólar USD=dólar €=euro EUR=euro £=libra kg=kilogramo g=gramo mg=miligramo km=kilómetro m=metro cm=centímetro
            mm=milímetro l=litro L=litro ml=mililitro GB=gigabyte MB=megabyte °C=grado °=grado km/h=kilómetro_por_hora
            """,
        UnitPlurals = """
            ₺=liras TL=liras $=dólares USD=dólares €=euros EUR=euros £=libras kg=kilogramos g=gramos mg=miligramos km=kilómetros m=metros
            cm=centímetros mm=milímetros l=litros L=litros ml=mililitros GB=gigabytes MB=megabytes °C=grados °=grados km/h=kilómetros_por_hora
            """,
        OneBeforeUnit = "un",
        LetterNames = """
            A=a B=be C=ce D=de E=e F=efe G=ge H=hache I=i J=jota K=ka L=ele M=eme N=ene Ñ=eñe O=o P=pe Q=cu R=erre S=ese T=te U=u V=uve
            W=uve_doble X=equis Y=ye Z=zeta
            """,
    };

    protected override string PronounceWord(string word) =>
        word.Length > AdverbEnding.Length + 2 && word.EndsWith(AdverbEnding, StringComparison.Ordinal)
            ? base.PronounceWord(word[..^AdverbEnding.Length]) + "mˈente"
            : base.PronounceWord(word);

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei) =>
        FindAccent(word, nuclei, Accents) is >= 0 and var accent ? accent
        : nuclei.Length > 1 && "aeiouns".Contains(word[^1], StringComparison.Ordinal) ? nuclei.Length - 2
        : nuclei.Length - 1;

    protected override string Finish(string phonemes) =>
        SoftStop().Replace(NasalBeforeLips().Replace(phonemes, "m"), m => m.Value switch { "b" => "β", "d" => "ð", _ => "ɣ" });

    [GeneratedRegex("[áéíóú]|[aeo]|(?<![aeoáéó])[iü](?![aeoáéóu])|(?<![aeoáéóqg])u(?![aeoáéói])|(?<=g)u(?![aeoáéói])|(?<=[^aeou])y$")]
    private static partial Regex Nucleus();

    [GeneratedRegex("(?<=[aeiouIAYWʊɾɾrsθðβɣjw][ ]?[ˈˌ]?)[bdɡ](?![ .,!?;:…—]|$)|(?<=l ?[ˈˌ]?)[bɡ]")]
    private static partial Regex SoftStop();

    [GeneratedRegex("n(?= [ˈˌ]?[pbm])")]
    private static partial Regex NasalBeforeLips();
}
