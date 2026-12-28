using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class DutchPronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzéëïöüèê",
        vowels: "aeiouyéëïöüèê",
        rules: """
            ^ver=vər ^be(?![eiu])(?=.*ˈ)=bə ^ge(?![eiu])(?=.*ˈ)=ɣə ^ont(?=.*ˈ)=ɔnt ^her(?=.*ˈ)=hər ^er(?=.*ˈ)=ər (?<=[aeiou].*)ge(?=[^aeiouy]+[aeiou].*[dt]$)=ɣə
            sch=sx isch=is ch=x ng(?=V[^n]|e)=ŋ ng=ŋ nk=ŋk ph=f th=t dt=t qu=kʋ ck=k
            tie$=tsi lijk=lək ig$=əx ig(?=e)=əɣ ij=ɛɪ ei=ɛɪ ui=œy ouw=ʌʊ auw=ʌʊ ou=ʌʊ au=ʌʊ ieuw=iw eeuw=eːw oei=uj ooi=oːj aai=aːj oe=u eu=øː ie=i ieu=iw
            eer=ɪːr aa=aː ee=eː oo=oː uu=y
            (?<!ˈ)e(?=(?:n|r|l|m|s|rs|ls|t|nd|rd|ns|re|ren|rde|len|lde|ne|de|den|te|ten)?$)=ə (?<=[ˈˌ].+)(?<!ˈ)e(?=C[aeiou])=ə
            (?<=ˈ)e(?=r[aeou])=ɪː oor(?=C|$)=oːr a(?=CV|V|$)=aː [eéèê](?=CV)=eː é$=eː i(?=CV|V|$)=i o(?=CV|V|$)=oː u(?=CV|V|w|$)=y
            a=ɑ e=ɛ é=eː è=ɛ ê=ɛ ë=ə i=ɪ ï=i o=ɔ ö=ɔ u=ø ü=y y=i
            bb=b dd=d ff=f gg=ɣ kk=k ll=l mm=m nn=n pp=p rr=r ss=s tt=t
            b$=p b(?=t|s)=p d$=t d(?=t|s)=t g$=x g(?=t|s|d)=x v$=f z$=s c(?=[ˈˌ]?[eiéy])=s c=k tj=tʲ
            b=b d=d f=f g=ɣ h=h j=j k=k l=l m=m n=n p=p q=k r=r s=s t=t v=v w=ʋ x=ks z=z
            """,
        unstressed: """
            ik de is het een je zijn dat hij van te in heb mijn er op we voor heeft en om me wat met aan naar ben kan die haar zal dit als wil maar zou bent of zich zij door zo ons
            hebt bij uit uw wij kunt ook werd wilt tot jouw mag na wou kon ge wordt ze jij hun 's hen kans
            """,
        weaklyStressed: """
            hebben hadden konden sommige jullie geen deze worden kunnen wilde zullen willen waren niets onze enige geweest gehad
            """,
        words: """
            een=ən het=hət de=də je=jə te=tə ze=zə we=ʋə me=mə ge=ɣə 's=s is=ɪs voor=vɔːr werd=ʋɛrt wereld=ʋˈɪːrəlt tevreden=təvrˈeːdən hotel=hoːtˈɛl beetje=bˈeːtʲə alsjeblieft=ˌɑlʃɛblˈift alstublieft=ˌɑlstøblˈift van=vɑn dat=dɑt wat=ʋɑt heb=hɛp er=ər op=ɔp en=ɛn om=ɔm met=mɛt ben=bɛn kan=kɑn zal=zɑl dit=dɪt als=ɑls
            wil=ʋɪl of=ɔf in=ɪn ik=ɪk uw=yʊ hun=høn tot=tɔt mag=mɑx kon=kɔn zo=zoː na=naː was=ʋˈɑs had=hˈɑt hem=hˈɛm nog=nˈɔx die=di niet=nˌit niets=nˌits één=ˈeːn
            jullie=jølˌi onze=ɔnzˌə dan=dˈɑn man=mˈɑn weg=ʋˈɛx dag=dˈɑx al=ˈɑl af=ˈɑf nooit=nˈoːjt ooit=ˈoːjt altijd=ˈɑltɛɪt waarom=ʋˈaːrɔm terug=tərˈøx alleen=ɑlˈeːn wanneer=ʋɑnˈɪr
            meer=mˈɪːr weer=ʋˈɪːr misschien=mɪsxˈin vandaag=vɑndˈaːx elkaar=ˈɛlkaːr hoeveel=huvˈeːl helemaal=hˌeːləmˈaːl allemaal=ˌɑləmˈaːl iedereen=ˌidɪːrˈeːn gewoon=ɣəʋˈoːn
            genoeg=ɣənˈux muziek=myzˈik familie=faːmˈilˌi idee=idˈeː koffie=kɔfˈi bus=bˈøs les=lˈɛs zes=zˈɛs plan=plˈɑn mis=mˈɪs per=pˈɛr net=nˈɛt bed=bˈɛt stad=stˈɑt kom=kˈɔm
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new DutchNumbers(),
        DecimalComma = "komma",
        DecimalPoint = "punt",
        Minus = "min",
        Percent = "procent",
        Range = "tot",
        Fraction = "gedeeld door",
        And = "en",
        Plus = "plus",
        EqualTo = "is gelijk aan",
        At = "apenstaartje",
        Link = "link",
        FullHour = "{0} uur",
        HourAndMinutes = "{0} uur {1}",
        Months = "januari februari maart april mei juni juli augustus september oktober november december",
        Abbreviations = """
            dhr=de_heer mevr=mevrouw dr=dokter prof=professor nr=nummer enz=enzovoort bijv=bijvoorbeeld blz=bladzijde ca=circa
            tel=telefoon
            """,
        Units = """
            ₺=lira TL=lira $=dollar USD=dollar €=euro EUR=euro £=pond kg=kilo g=gram mg=milligram km=kilometer m=meter cm=centimeter
            mm=millimeter l=liter L=liter ml=milliliter GB=gigabyte MB=megabyte °C=graden °=graden km/h=kilometer_per_uur
            """,
        LetterNames = """
            A=aa B=bee C=see D=dee E=ee F=ef G=gee H=haa I=ie J=jee K=kaa L=el M=em N=en O=oo P=pee Q=kuu R=er S=es T=tee U=uu V=vee
            W=wee X=iks Y=ij Z=zet
            """,
    };

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei)
    {
        if (nuclei.Length < 2)
        {
            return nuclei.Length - 1;
        }

        if (SecondSyllable().IsMatch(word))
        {
            return 1;
        }

        if (LateStress().Match(word) is { Success: true } ending)
        {
            return Array.FindIndex(nuclei, n => n >= ending.Index);
        }

        return UnstressedPrefix().Match(word) is { Success: true } prefix ? Array.FindIndex(nuclei, n => n >= prefix.Length) : 0;
    }

    protected override IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed) => [];

    [GeneratedRegex("ooi|aai|oei|ij|ei|ui|ou|au|oe|eu|ie|aa|ee|oo|uu|(?<!q)u|[aeioyéëïöüèê]")]
    private static partial Regex Nucleus();

    [GeneratedRegex("(?<=[aeiou].*)(?:tie(?:s)?|teit(?:en)?|eer(?:t|de|den)?|eem|emen(?<=bl.*)|eek|ies|eau(?:s)?|ent(?:en)?|ment(?:en)?|ant(?:en)?|ist(?:en)?|eur(?:s)?|iek(?:e)?|aal|ier(?:en)?|ij(?:en)?)$")]
    private static partial Regex LateStress();

    [GeneratedRegex("^(?:zoals|vandaan|vanavond|vanmorgen|vanmiddag|onmogelijk|persoon|ervan|ervoor|ermee|erop|eraan|eruit|erin|daarom|voorbij|vooruit|computer|kantoor|natuur|cultuur|figuur|restaurant|station|banaan|tomaat|april|augustus|oktober|november|december|september|januari|februari|benzine|machine|gitaar|sigaret|omhoog|omlaag|opnieuw|tevreden|misschien|appart|japan|amerika|europa|italië|vertrek|tenzij|hoewel|voordat|totdat|meteen)")]
    private static partial Regex SecondSyllable();

    [GeneratedRegex("^(?:ge|be|ver|ont|er|her)(?=(?>[^aeiouy]*)(?!e(?:n|r|l|s|t|m|rs|nd|ls|re|ren|rd|ne|len)?$)[aeiouy])(?<!(?:ge|be)(?=[eiu]))")]
    private static partial Regex UnstressedPrefix();
}
