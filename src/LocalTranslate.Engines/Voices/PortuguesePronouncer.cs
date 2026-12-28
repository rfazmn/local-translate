using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class PortuguesePronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzáâãàçéêíóôõúü",
        vowels: "aeiouáâãàéêíóôõúüy",
        rules: """
            ão=ɐ̃ʊ̃ ãe=ɐ̃ɪ̃ õe=õj am$=ɐ̃ʊ̃ [eéê]m$=Aŋ [eé]ns$=Aŋs
            [aãâ]n(?=[bcçdfgjklmpqrstvxz]|$)=ɐ̃ŋ [aâ]m(?=[pb])=ɐ̃m [eê]n(?=[bcçdfgjklmpqrstvxz]|$)=Aŋ [eê]m(?=[pb])=Am [ií]n(?=[bcçdfgjklmpqrstvxz]|$)=iŋ
            [ií]m(?=[pb])=im im$=iŋ [oô]n(?=[bcçdfgjklmpqrstvxz]|$)=oŋ [oô]m(?=[pb])=om om$=oŋ [uú]n(?=[bcçdfgjklmpqrstvxz]|$)=ũŋ [uú]m(?=[pb])=ũm um$=ũŋ
            ã=ɐ̃ õ=õ [aâ](?=nh)=ɐ̃ (?<=ˈ)[aâ](?=[mn]V)=ɐ̃ a(?=[mn]V)=æ
            a[iy](?!nh|[nmlrz](?:$|[bcçdfgjklmpqrstvxz]))=I a[uo](?![nmlrz](?:$|[bcçdfgjklmpqrstvxz]))=W a[iy]=ai [aá]l(?![hl]|V)=W
            ei(?=a)=ɛɪ e[iy](?!nh|[nmlrz](?:$|[bcçdfgjklmpqrstvxz]))=A ei(?=a)=ɛɪ éi=ɛɪ éu=ɛʊ eu=eʊ [eêé]l(?![hl]|V)=eʊ ou=ow ói=ɔɪ o[iy]=oɪ ui=uɪ iu=iʊ [ií]l(?![hl]|V)=iʊ
            as$=æs a$=æ es$=ys (?<!ˈ)e$=y os$=ʊs (?<!ˈ)o$=ʊ
            á=a à=a a=a é=ɛ ê=e (?<=ˈ)e(?=r[aoe]s?$|l[ao]s?$|ss?[ao]s?$|st[a]s?$|v[ea]s?$|rt|rs|rd|gu|i[ao]|br|t[aeo]s?$)=ɛ e=e í=i ó=ɔ ô=o
            (?<=ˈ)o(?=r[aei]|s[ts][ao]|l[aeto]|v[ae]|rt|t[aeo]|d[e]|g[aio]|c[aoe]|p[aeo]|b[ao]|z$|f)=ɔ o=o ú=u ü=w
            qu(?=[ˈˌ]?[eiéêí])=k qu(?=V)=kw q=k gu(?=[ˈˌ]?[eiéêí])=ɡ gu(?=[ˈˌ]?[aoáãâ])=ɡw u=u
            (?<=ˈ.+)i(?=V)=j i=i y=i
            ch=ʃ lh=lj nh=ɲ ph=f th=t ss=s sc(?=[ˈˌ]?[eiéêí])=s sç=s xc(?=[ˈˌ]?[eiéêí])=s c(?=[ˈˌ]?[eiéêí])=s ç=s c=k
            (?<=[aeiouáâãàéêíóôõú])s(?=V)=z s(?=[bdgmnvrl])=z s=s (?<=^[ˈˌ]?e)x(?=V)=z x(?=[bcdfgjklmpqrstv])=s x=ʃ z$=s z=z
            t(?=[ˈˌ]?[ií]|es?$)=ʧ d(?=[ˈˌ]?[ií]|es?$)=ʤ
            rr=x ^r=x (?<=[nls])r=x (?<=[aeiouáâãàéêíóôõú])r(?=V)=ɾ r$=r (?<=[aeiouáâãàéêíóôõú])r=ɾə r=r
            g(?=[ˈˌ]?[eiéêí])=ʒ g=ɡ j=ʒ h= ll=l nn=n mm=m
            b=b d=d f=f k=k l=l m=m n=n p=p t=t v=v w=w
            """,
        unstressed: """
            o a os as que eu é de um em e por do no na me meu seu te se são à às ao aos da dos das nos nas ou mas foi vai sei sou há com nós fui tem têm lhe tu vou vão ser ter meus seus teu
            """,
        weaklyStressed: """
            não você para uma está ele ela este esta esse era minha tua sua como estava estou tenho tinha pode posso vocês estão nunca onde eles elas quando nossa até sempre
            fazer estar estamos será numa num
            """,
        words: """
            que=ky muito=mwˈiŋtʊ muita=mwˈiŋtæ muitos=mwˈiŋtʊs muitas=mwˈiŋtæs tem=tAŋ têm=tAŋ um=ũŋ em=ˈAŋ com=koŋ lhe=ʎˈy os=ʊs o=ʊ a=a as=as da=da na=na das=das nas=nas mas=mas à=ˌaː às=aːz ser=ser ter=ter meus=meʊs seus=seʊs teu=teʊ quer=kˈɛr melhor=meljˈɔr qualquer=kwWkˌɛr sobre=sˈobry pelo=pˈelʊ pela=pˈelæ e=i de=ʤy se=sy me=my te=ʧy
            do=dʊ no=nʊ
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new PortugueseNumbers(),
        DecimalComma = "vírgula",
        DecimalPoint = "ponto",
        Minus = "menos",
        Percent = "por cento",
        Range = "a",
        Fraction = "sobre",
        And = "e",
        Plus = "mais",
        EqualTo = "igual a",
        At = "arroba",
        Link = "link",
        FullHour = "{0} horas",
        HourAndMinutes = "{0} e {1}",
        Date = "{0} de {1} de {2}",
        Months = "janeiro fevereiro março abril maio junho julho agosto setembro outubro novembro dezembro",
        Abbreviations = """
            sr=senhor sra=senhora dr=doutor dra=doutora prof=professor profa=professora etc=etcétera pág=página tel=telefone núm=número
            """,
        Units = """
            ₺=lira TL=lira $=dólar USD=dólar €=euro EUR=euro £=libra kg=quilo g=grama mg=miligrama km=quilômetro m=metro cm=centímetro
            mm=milímetro l=litro L=litro ml=mililitro GB=gigabyte MB=megabyte °C=grau °=grau km/h=quilômetro_por_hora
            """,
        UnitPlurals = """
            ₺=liras TL=liras $=dólares USD=dólares €=euros EUR=euros £=libras kg=quilos g=gramas mg=miligramas km=quilômetros m=metros
            cm=centímetros mm=milímetros l=litros L=litros ml=mililitros GB=gigabytes MB=megabytes °C=graus °=graus
            km/h=quilômetros_por_hora
            """,
        LetterNames = """
            A=a B=bê C=cê D=dê E=é F=efe G=gê H=agá I=i J=jota K=cá L=ele M=eme N=ene O=ó P=pê Q=quê R=erre S=esse T=tê U=u V=vê
            W=dáblio X=xis Y=ípsilon Z=zê
            """,
    };

    private const string Accents = "áâéêíóôú";

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei) =>
        FindAccent(word, nuclei, Accents) is >= 0 and var accent ? accent
        : FindAccent(word, nuclei, "ãõ") is >= 0 and var nasal ? nasal
        : nuclei.Length > 1 && WeakEnding().IsMatch(word) ? nuclei.Length - 2
        : nuclei.Length - 1;

    protected override IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed) => nuclei.Length > 2 && stressed > 0 ? [0] : [];

    protected override string Finish(string phonemes) => FinalO().Replace(FinalE().Replace(FinalR().Replace(FinalS().Replace(phonemes, "z"), "ɾ"), "j"), "w");

    [GeneratedRegex("[áâãàéêíóôõú]|[aeo]|(?<![aeoáâãéêóôõ])i|(?<![aeoiáâãéêíóôõqg])u|(?<=g)u(?![aeiouáâãéêíóôõ])|(?<=[aeo])i(?=nh|[nmlrz](?:$|[^aeiouh]))|(?<=[aeoi])u(?=[nmlrz](?:$|[^aeiouh]))")]
    private static partial Regex Nucleus();

    [GeneratedRegex("(?:[aeo]s?|[ae]m|ens)$")]
    private static partial Regex WeakEnding();

    [GeneratedRegex("s(?= [ˈˌ]?[aeiouAIOWYæɐɛɔʊũõybdɡvzʒʤmnlʎ])")]
    private static partial Regex FinalS();

    [GeneratedRegex("r(?= [ˈˌ]?[aeiouAIOWYæɐɛɔʊũõy])")]
    private static partial Regex FinalR();

    [GeneratedRegex("(?<=[^ ˈˌk])y(?= [ˈˌ]?[aeouAIOWYæɐɛɔʊũõ])")]
    private static partial Regex FinalE();

    [GeneratedRegex("(?<=[^ ˈˌeɐ̃])ʊ(?= [ˈˌ]?[aeiAIOWYæɐɛɔũõy])")]
    private static partial Regex FinalO();
}
