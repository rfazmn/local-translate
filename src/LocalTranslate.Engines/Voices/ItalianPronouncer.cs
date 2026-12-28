using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class ItalianPronouncer() : RulePronouncer(Profile, Rules)
{
    private const string Accents = "àèéìíîòóùú";

    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzàèéìíîòóùú'",
        vowels: "aeiouàèéìíîòóùúy",
        rules: """
            '= gli(?=[ˈˌ]?[aeouàèéòóù])=ʎ gl(?=[ˈˌ]?i)=ʎ ^gn=ɲ gn(?=ˈ)=ɲ gn=ɲɲ sc(?=[ˈˌ]?[ièìí])i?(?=[ˈˌ]?[aou])=ʃ sci(?=[ˈˌ]?[aeouàòóù])=ʃ sc(?=[ˈˌ]?[eièéìí])=ʃ sch=sk
            cci(?=[ˈˌ]?[aeouàòóù])=ʧː cc(?=[ˈˌ]?[eièéìí])=ʧː cch=kː cqu=kːw cc=kː ci(?=[ˈˌ]?[aeouàòóù])=ʧ c(?=[ˈˌ]?[eièéìí])=ʧ ch=k c=k
            ggi(?=[ˈˌ]?[aeouàòóù])=ʤː gg(?=[ˈˌ]?[eièéìí])=ʤː gg=ɡː gi(?=[ˈˌ]?[aeouàòóù])=ʤ g(?=[ˈˌ]?[eièéìí])=ʤ gh=ɡ
            qu=kw q=k gu(?=V)=ɡw g=ɡ n(?=g(?![ˈˌ]?[eièéìí]))=ŋ ph=f th=t
            zz=ʦː ^z=ʣ z=ʦ ss=S (?<=[aeiouàèéìíòóùú])s(?=V)=z s(?=[bdglmnrv])=z s=s
            bb=bː dd=dː ff=ff kk=kː pp=pː tt=tː rr=rɾ h= j=j w=w x=ks
            à=a è=ɛ é=e [ìíî]=i ò=ɔ ó=o [ùú]=u
            ai$=aj ei$=ɛi (?<=ˈ)ei=ɛi au=aʊ
            i(?=[ˈˌ][aeouàèéòóù])=j i(?=[aeouàèéòóù][^$])=j (?<=[aeou])i$=i (?<!ˈ)i$=ɪ i=i y=i
            (?<=ˈ)u=u (?<=^|[^ˈ])u(?=[ˈˌ][oò])=ʊ u(?=[aeiouàèéìòó])=ʊ (?<!ˈ)u=ʊ u=u
            (?<=[iu]ˈ)e=ɛ (?<=ˈ)e(?=nt[ei]$|nz|nd|mp|ll[aoe]$|bb|rs|rt|rr|st[aeior]|rn|gg|cc|ns[aeio]|v[aoi]$|ss[oaie]$|i$|zz)=ɛ
            (?<=[uʊ]ˈ)o=ɔ (?<=ˈ)o(?=s[aeio]|tt|gg|ss|cc|rt|ld|ll|pp|rd|lt[ae]|v[ao]$|ro$|ria|pr|t[oa]$|l[iao]g|d[oi]|f|bb|lg|rs|m[io]n|m$)=ɔ (?<=ˈ)o(?=st[aeio]$)=o (?<=ˈ)o$=ɔ
            a=a b=b d=d e=e f=f k=k l=l m=m n=n o=o p=p r=r t=t v=v
            """,
        unstressed: """
            il lo la i gli le un a di da in con per e o ma se che mi ti si ci vi ne li del nel dal al sul col ad ed non è ho ha hai più tu ai chi quel su
            c'è l'ha l'ho cui
            """,
        weaklyStressed: """
            una sono perché questo questa queste questi lui lei noi mio mia mie suo sua suoi tuo tua tuoi era ero hanno avete della delle dello degli
            dei alla alle allo agli sulla sulle sullo dalla dalle anche come siamo siete abbiamo aveva ogni senza nostra nostro vostra vostro vuole
            quella quelle quello mentre buon sia nessuno sarà
            """,
        words: """
            una=ˌʊna più=pjʊ i=i sua=sˌʊa suo=sˌʊo tua=tˌʊa tuo=tˌʊo era=ˌɛra ero=ˌɛro erano=ˈɛrano bene=bˈɛne deve=dˈɛve questo=kwˌesto questa=kwˌesta questi=kwˌestɪ
            queste=kwˌeste quello=kwˈello quella=kwˌella quelli=kwˈellɪ quelle=kwˌelle della=dˌella delle=dˌelle dello=dˌello nella=nˈella nelle=nˈelle nello=nˈello siete=sjˌete
            mentre=mˌentre dentro=dˈentro stesso=stˈeSo stessa=stˈeSa spesso=spˈeSo lui=lˈui loro=lˌɔro me=me te=te mai=maj sei=sˌɛi lei=lˌɛi nei=nˈei nessuno=neSˌʊno tom=tˈɔm
            sulla=sˌʊlla computer=kompjˈuter internet=ˈinternet meglio=mˈɛʎo problema=problˈɛma buon=bwˌɔn essere=ˈɛSere foto=fˈɔto dove=dˈove perché=perkˌe
            c'è=ʧe l'ho=lo l'ha=la hai=aj cui=kˈuj qui=kwˈi mary=mˈɛːɾɪ dei=dˌA
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new ItalianNumbers(),
        DecimalComma = "virgola",
        DecimalPoint = "punto",
        Minus = "meno",
        Percent = "per cento",
        Range = "a",
        Fraction = "fratto",
        And = "e",
        Plus = "più",
        EqualTo = "uguale a",
        At = "chiocciola",
        Link = "collegamento",
        HourAndMinutes = "{0} e {1}",
        Months = "gennaio febbraio marzo aprile maggio giugno luglio agosto settembre ottobre novembre dicembre",
        Abbreviations = """
            sig=signor sigg=signori dott=dottor prof=professor avv=avvocato ing=ingegner ecc=eccetera pag=pagina tel=telefono dr=dottor
            """,
        Units = """
            ₺=lira TL=lira $=dollaro USD=dollaro €=euro EUR=euro £=sterlina kg=chilogrammo g=grammo mg=milligrammo km=chilometro m=metro
            cm=centimetro mm=millimetro l=litro L=litro ml=millilitro GB=gigabyte MB=megabyte °C=grado °=grado km/h=chilometro_orario
            """,
        UnitPlurals = """
            ₺=lire TL=lire $=dollari USD=dollari £=sterline kg=chilogrammi g=grammi mg=milligrammi km=chilometri m=metri cm=centimetri
            mm=millimetri l=litri L=litri ml=millilitri °C=gradi °=gradi km/h=chilometri_orari
            """,
        OneBeforeUnit = "un",
        LetterNames = """
            A=a B=bi C=ci D=di E=e F=effe G=gi H=acca I=i J=gei K=cappa L=elle M=emme N=enne O=o P=pi Q=cu R=erre S=esse T=ti U=u V=vu
            W=vu_doppia X=ics Y=ipsilon Z=zeta
            """,
    };

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei) =>
        FindAccent(word, nuclei, Accents) is >= 0 and var accent ? accent
        : LateStress().IsMatch(word) ? nuclei.Length - 1
        : nuclei.Length > 2 && EarlyStress().IsMatch(word) ? nuclei.Length - 3
        : nuclei.Length > 1 && !word.EndsWith('\'') && Rules.Vowels.Contains(word[^1], StringComparison.Ordinal) ? nuclei.Length - 2
        : nuclei.Length - 1;

    protected override IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed) => [];

    [GeneratedRegex("[àèéìíîòóùú]|[aeo]|(?<![aeoq])i(?![aeou])|(?<![aeoqg])u(?![aeio])|(?<=^[^aeiou]*)[iu](?=[aeo]$)|(?<=g)u(?![aeio])|(?<=[^aeiou])y|(?<=(?:oliz|alatt|logs|gelos|energ|onom|armac|pagn|legr|ban|sof|graf|pazz|bug|mag|olog|craz|birrer|turch|tur|trator|libr[ae]r))i(?=[ae]$)")]
    private static partial Regex Nucleus();

    [GeneratedRegex("rei$|(?:oliz|alatt|gelos|energ|onom|armac|pagn|legr|alban|sof|graf|pazz|bug|mag|olog|craz|birrer|turch|trator|libr[ae]r)i[ae]$")]
    private static partial Regex LateStress();

    [GeneratedRegex("(?:[ai]bil[ei]|evol[ei]|issim[oaie]|esim[oaie]|olog[oi]|graf[oi]|metr[oi]|(?<!am|nem|ant|ntr)ic[oai]|ich[ei]|(?<!u)id[oaie]|[cs]ol[oaie]|[ae]ss?ero|[aei]vano|ebbero|(?:gg|rr|tt|nd|rd|ns|ng|nc|lg|iv|ed|rg|ld|mp|ut|st|sc|ov|et|ett|om)ere|ff?icil[ei]|acil[ei]|[aeo]v[oa]l[oaie]|iovan[ei]|etter[ae]|acchin[ae]|(?:gli|cci|gg|iv|ed|nd|ng|c|ss|tt|v|rr|lg|ld|rd|m)ono|(?:rl|ns|ngi|rm|lv|rr|cc|rt|nd|st|gli|ci|it|tt|ch)ano|[aei]ssimo|ander[eo]|inder[eo]|idere|uder[eo]|umer[oi]|amer[ae]|ober[oa]|oper[ao]|enerd[ìi]|abat[oi]|omenic[ao]|ultim[oaie]|rossim[oaie]|inim[oaie]|assim[oaie])$(?<!sono|dono|romano|itano|cristiano)")]
    private static partial Regex EarlyStress();
}
