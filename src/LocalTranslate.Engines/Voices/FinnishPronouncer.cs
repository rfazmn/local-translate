using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class FinnishPronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzäöåš",
        vowels: "aeiouyäöå",
        rules: """
            aa=aː ee=eː (?<=ˈ)ii=iː ii=ɪː oo=oː uu=uː yy=yː ää=æː öö=øː
            (?<=[ˈˌ])i=i (?<=[aeouyäöå])i=i i=ɪ a=a e=e o=o u=u y=y ä=æ ö=ø å=oː
            kk=kː pp=pː tt=tː nk=ŋk ng=ŋŋ b=b c=k d=d f=f g=ɡ h=h j=j k=k l=l m=m n=n p=p q=k r=r s=s š=ʃ t=t v=v w=v x=ks z=ʦ
            """,
        unstressed: """
            on ei se en ja he me ne te tuo nuo vai tai hän et
            """,
        weaklyStressed: """
            oli minä olen ole olemme olette olet ovat tämä sinä mutta olla olisi ollut olivat olin näitä tässä tämän nämä tästä tätä joka jotka jonka jossa emme eivät vähän
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new FinnishNumbers(),
        DecimalComma = "pilkku",
        DecimalPoint = "piste",
        Minus = "miinus",
        Percent = "prosenttia",
        Fraction = "kautta",
        And = "ja",
        Plus = "plus",
        EqualTo = "on yhtä kuin",
        At = "ät",
        Link = "linkki",
        HasOrdinalDots = true,
        HasOrdinalDays = true,
        Months = "tammikuuta helmikuuta maaliskuuta huhtikuuta toukokuuta kesäkuuta heinäkuuta elokuuta syyskuuta lokakuuta marraskuuta joulukuuta",
        Abbreviations = """
            dr=tohtori esim=esimerkiksi ks=katso jne=ja_niin_edelleen eaa=ennen_ajanlaskun_alkua n=noin klo=kello puh=puhelin
            """,
        Units = """
            ₺=liira TL=liira $=dollari USD=dollari €=euro EUR=euro £=punta kg=kilo g=gramma mg=milligramma km=kilometri m=metri
            cm=senttimetri mm=millimetri l=litra L=litra ml=millilitra GB=gigatavu MB=megatavu °C=aste °=aste km/h=kilometri_tunnissa
            """,
        UnitPlurals = """
            ₺=liiraa TL=liiraa $=dollaria USD=dollaria €=euroa EUR=euroa £=puntaa kg=kiloa g=grammaa mg=milligrammaa km=kilometriä
            m=metriä cm=senttimetriä mm=millimetriä l=litraa L=litraa ml=millilitraa GB=gigatavua MB=megatavua °C=astetta °=astetta
            km/h=kilometriä_tunnissa
            """,
        LetterNames = """
            A=aa B=bee C=see D=dee E=ee F=äf G=gee H=hoo I=ii J=jii K=koo L=äl M=äm N=än O=oo P=pee Q=kuu R=är S=äs T=tee U=uu V=vee
            W=kaksoisvee X=äks Y=yy Z=tset Ä=ää Ö=öö
            """,
        Vowels = "AEIOUYÄÖ",
    };

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei) => nuclei.Length > 0 ? 0 : -1;

    protected override IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed)
    {
        for (var i = 2; i < nuclei.Length - 1; i += 2)
        {
            if (i + 1 < nuclei.Length - 1 && LightSyllable().IsMatch(word, nuclei[i]) && !LightSyllable().IsMatch(word, nuclei[i + 1]))
            {
                i++;
            }

            yield return i;
        }
    }

    protected override string Finish(string phonemes) => BeforeLips().Replace(BeforeK().Replace(phonemes, "ŋ"), "m");

    [GeneratedRegex("aa|ee|ii|oo|uu|yy|ää|öö|[aeouyäö]i|[aeio]u|[eiäö]y|uo|ie|yö|[aeiouyäöå]")]
    private static partial Regex Nucleus();

    [GeneratedRegex(@"\G[aeiouyäöå](?:[^aeiouyäöå]?[aeiouyäöå]|$)")]
    private static partial Regex LightSyllable();

    [GeneratedRegex("n(?= [ˈˌ]?[kɡ])")]
    private static partial Regex BeforeK();

    [GeneratedRegex("n(?= [ˈˌ]?[pbm])")]
    private static partial Regex BeforeLips();
}
