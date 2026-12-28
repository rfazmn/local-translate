using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class GermanPronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzäöüßé",
        vowels: "aeiouyäöüé",
        rules: """
            ^ver=fɛɾ ^zer=ʦɛɾ ^ent(?=.*ˈ)=ɛnt ^emp(?=.*ˈ)=ɛmp ^er(?=.*ˈ)=ɛɾ ^be(?=.*ˈ)=bə ^ge(?=.*ˈ)=ɡə (?<=[aeiou].*)ge(?=[^aeiouyäöüˈ]+[aeiouäöü].*t$)=ɡə
            tion=ʦiːoːn tsch=ʧ sch=ʃ (?<=^|ge|be|ver|er|un|aus|an|auf|ein)sp=ʃp (?<=^|ge|be|ver|er|un|aus|an|auf|ein)st(?!$)=ʃt
            chs(?!t)=ks (?<=[ao]|(?<![eä])u)ch=x ^ch(?=[ˈˌ]?[aolr])=k ch=ç ck=k ph=f th=t dt=t tz=ʦ z=ʦ qu=kv ng(?!V[^n])=ŋ ng(?=[ˈˌ]?e)=ŋ nk=ŋk nn=n mm=m ll=l rr=r ff=f pp=p bb=b dd=d gg=ɡ tt=t ss=s zz=ʦ kk=k
            lich=lɪç isch=ɪʃ ig$=ɪç ig(?=t|s|k|h|l)=ɪç ig(?=e)=ɪɡ ung=ʊŋ
            ieh?=iː ei=I ai=I ey=I ay=I au=W [eä]u=ɔø aa=ɑː ee=eː oo=oː
            (?<!ˈ)er$=ɜ (?<!ˈ)er(?=[sn]$|[sn]t$)=ɜ (?<!ˈ)ern$=ɜn (?<!ˈ)e(?=(?:n|l|m|s|t|st|nd|ns|te|ten|tes|ter|test|ne|nen|re|ren|rem|res|le|len)?$)=ə
            (?<=[ˈˌ].+)(?<!ˈ)er(?=C)=ɜ (?<=[ˈˌ].+)(?<!ˈ)e(?=C[aeiouäöü])=ə
            ^hin=hɪn ^her(?=ˈ)=hɛr um$=ʊm (?<=^ˈ)er(?=st)=eːɾ (?<=sˈ?)uch=uːx (?<=flˈ?)ug=uːk (?<=fr)üh=yː (?<=fˈ?)uß=ʊs mal(?=s?$)=mɑːl tag(?=s?$)=tɑːk bar(?=$|e)=bɑːɾ (?<=ˈ)a(?=(?:C?V|h|C$|[bg]s?t|ß))=ɑː (?<=ˈ)[eé](?=(?:C?V|h|C$|[bg]s?t|ß))=eː (?<=ˈ)i(?=(?:C?V|h|C$|[bg]s?t|ß))=iː (?<=ˈ)o(?=(?:C?V|h|C$|[bg]s?t|ß))=oː (?<=ˈ)u(?=(?:C?V|h|C$|[bg]s?t|ß))=uː ä(?=(?:C?V|h|C$|[bg]s?t|ß))=ɛː (?<=ˈ)ö(?=(?:C?V|h|C$|[bg]s?t|ß))=øː (?<=ˈ)[üy](?=(?:C?V|h|C$|[bg]s?t|ß))=yː ö(?=CV|h)=øː [üy](?=CV|h)=yː
            a$=ɑː a(?=h)=ɑː i$=iː o(?=CV|$|h)=oː u(?=CV|$|h)=uː [eé](?=CV|h)=eː i(?=CV)=iː (?<=ˈ.+)i(?=V)=ɪ i(?=V)=iː
            ur(?=[bdfgklmnpstzc])=ʊɐ a=a e=ɛ é=eː i=ɪ o=ɔ u=ʊ ä=ɛ ö=œ ü=ʏ y=ʏ
            (?<=[aeiouäöü])h(?!ˈ)= h=h (?<=[bdgptk])r=ɾ r(?=V)=r r=ɾ
            ^s(?=V)=z (?<=[aeiouyäöülnrm])s(?=V)=z (?<=^(?:ge|be|ver|zu|an|aus|un|er))s(?=V)=z s=s ß=s
            b(?=$|[sfkptc])=p d(?=$|[sfkptcl])=t g(?=te)=ɡ g(?=$|[sfkptc])=k
            b=b c=k d=d f=f g=ɡ j=j k=k l=l m=m n=n p=p t=t v=f w=v x=ks q=k
            """,
        unstressed: """
            ich ist sie das die du der zu er es in ein hat und ihr den mit wir sich wie dass auf mir mich von war sind dem als noch man so im für bin hast sein dir nach an
            um bist zum dich uns will mein ihn ihm am wer euch des doch bei willst da dein zur bis durch vom waren denn dies beim seit habe hattest daß los wollte wollten
            wollen wollt hab seid
            """,
        weaklyStressed: """
            eine kann wenn einen haben schon diese werden aus jetzt über einer einem wurde dieses seine vor auch aber oder hatte werde wo ihre kannst ob ganz dieser meinen deine
            können weil soll sollen seinen ihren unter ihnen wir diesen meiner deinen sollte unsere ihrem hätten hättest hätte wirst meinem diesem gegen könnt werdet worden
            wurden meine keine wird ihrer seiner seinem wäre
            """,
        words: """
            hat=hat das=das man=man mit=mɪt an=an bis=bɪs es=ɛs was=vˈas ab=ˈap um=ʊm im=ɪm am=am in=ɪn von=fɔn vom=fɔm zum=ʦʊm bin=bɪn weg=vˈɛk ob=ˌɔp des=dɛs er=ɛɾ der=dɛɾ
            den=deːn wer=vˈeːɾ sie=ziː die=diː wie=viː du=duː zu=ʦuː ihr=iːɾ wir=viːɾ mir=miːɾ dir=diːɾ war=vɑːɾ so=zoː für=fyːɾ nach=nɑːx habe=hɑːbə ihn=iːn ihm=iːm wo=vˌoː da=dɑː
            warum=vɑːrˈʊm zurück=ʦuːrˈʏk vielleicht=fɪlˈIçt überhaupt=ˌyːbɜhˈWpt allein=alˈIn damit=dɑːmˈɪt davon=dɑːfˈɔn dazu=dɑːʦˈuː daran=dɑːrˈan darüber=dɑːrˈyːbɜ
            darauf=dɑːrˈWf dabei=dɑːbˈI dafür=dɑːfˈyːɾ zusammen=ʦuːzˈamən durch=dʊɐç wurde=vˌʊɐdə wurden=vˌʊɐdən vor=fˌɔɾ jetzt=jˌɛʦt sofort=zoːfˈɔɾt obwohl=ɔpvˈoːl
            bevor=bəfˈoːɾ jedoch=jeːdˈɔx natürlich=natˈyːɾlɪç mal=mˈɑːl uhr=ˈuːɾ bus=bˈʊs buch=bˈuːx bücher=bˈyːçɜ kuchen=kˈuːxən tag=tˈɑːk mond=mˈoːnt erst=ˈeːɾst
            schon=ʃˌoːn kaffee=kˈafeː gestern=ɡˈɛstɜn nächste=nˈɛçstə nächsten=nˈɛçstən hoch=hˈoːx sprache=ʃpɾˈɑːxə sprachen=ʃpɾˈɑːxən besuchen=bəzˈuːxən suchen=zˈuːxən
            suche=zˈuːxə versuchen=fɛɾzˈuːxən tom=tˈɔm toms=tˈoːms maria=marˈiːɑː dem=deːm etwas=ˈɛtvɑːs einmal=ˈInmˌɑːl zur=ʦuːɾ waren=vɑːrən los=lˈoːs mädchen=mˈɛːdçən stadt=ʃtˈat
            schläft=ʃlˈɛːft schlafen=ʃlˈɑːfən schlaf=ʃlˈɑːf problem=pɾoːblˈeːm kaputt=kˈɑpʊt hin=hˈɪn pizza=pˈɪʦɑː unsere=ˌʊnzrə
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new GermanNumbers(),
        DecimalComma = "Komma",
        DecimalPoint = "Punkt",
        Minus = "minus",
        Percent = "Prozent",
        Range = "bis",
        Fraction = "durch",
        And = "und",
        Plus = "plus",
        EqualTo = "gleich",
        At = "ät",
        Link = "Link",
        FullHour = "{0} Uhr",
        HourAndMinutes = "{0} Uhr {1}",
        HasOrdinalDots = true,
        HasOrdinalDays = true,
        Months = "Januar Februar März April Mai Juni Juli August September Oktober November Dezember",
        Abbreviations = """
            hr=Herr fr=Frau dr=Doktor prof=Professor nr=Nummer str=Straße usw=und_so_weiter bzw=beziehungsweise ca=zirka
            ggf=gegebenenfalls evtl=eventuell inkl=inklusive vgl=vergleiche tel=Telefon
            """,
        Units = """
            ₺=Lira TL=Lira $=Dollar USD=Dollar €=Euro EUR=Euro £=Pfund kg=Kilogramm g=Gramm mg=Milligramm km=Kilometer m=Meter
            cm=Zentimeter mm=Millimeter l=Liter L=Liter ml=Milliliter GB=Gigabyte MB=Megabyte °C=Grad °=Grad km/h=Kilometer_pro_Stunde
            """,
        OneBeforeUnit = "ein",
        LetterNames = """
            A=ah B=beh C=zeh D=deh E=eh F=eff G=geh H=hah I=ih J=jott K=kah L=ell M=emm N=enn O=oh P=peh Q=kuh R=err S=ess T=teh U=uh
            V=fau W=weh X=ix Y=üpsilon Z=zett Ä=äh Ö=öh Ü=üh
            """,
        Vowels = "AEIOUYÄÖÜ",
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

    [GeneratedRegex("ei|ai|au|eu|äu|ie|aa|ee|oo|ey|ay|(?<!q)u|[aeioyäöüé]")]
    private static partial Regex Nucleus();

    [GeneratedRegex("(?<=[aeiouäöü].*)(?:ion(?:en)?|tät(?:en)?|ier(?:en|t|te|ten|st|e|ung|t?en)|ei(?:en)?|ment(?:e|en|s)?|ent(?:en|in)?|ant(?:en|in)?|ist(?:en|in)?|eur(?:e|en)?|enz(?:en)?|anz(?:en)?|ell(?:e|en|er|es)?|ös(?:e|en|er|es)?|em(?:e|en|s)|blem|stem|ekt(?:e|en)?|iv|ik|ur(?:en)?|on|al)$(?<!(?:ch|t|n)(?:e|en|ent)$)(?<!abend|(?:schw|arb|schn).*|einmal|technik|end|ung(?:en)?|son|lisch)")]
    private static partial Regex LateStress();

    [GeneratedRegex("^(?:da|wo|hin|her)r?(?:hin|her|um|aus|auf|ein|ab|an|in|unter|über|durch|vor|mit|bei|nach|zu|für|von|gegen|raus|rein|rüber|runter)$|^(?:sogar|famili|franz|minute|austral|theater|person|kartof|april|august|oktob|novemb|dezemb|septemb|heirat|geheirat|zuerst|zufrieden|geradeaus|interess|soweit|darum|restaur|natur|kultur|computer|gitarre|toilet|zitron|banan|tomat|erinner|überrasch|übersetz|unterhalt|italien|amerika|europ|spazier|zusamm|zurück)")]
    private static partial Regex SecondSyllable();

    [GeneratedRegex("^(?:ge|be|ver|zer|er|ent|emp|miss)(?=(?>[^aeiouyäöü]*)(?!e(?:n|r|l|s|t|m|rn|ln|st|nd|ns|rs|te|ne|ren|len)?$)[aeiouyäöü])(?<!be(?=i)|ge(?=[iu]))")]
    private static partial Regex UnstressedPrefix();
}
