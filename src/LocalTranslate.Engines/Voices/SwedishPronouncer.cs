using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class SwedishPronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzåäöé",
        vowels: "aeiouyåäöé",
        rules: """
            tˈion=sxˈuːn sˈion=sxˈuːn tion=sxuːn sion=sxuːn stj=sx skj=sx sj=sx sch=ʃ sk(?=ˈ[eiyäö])=sx tj=ɕ kj=ɕ k(?=ˈ[eiyäö])=ɕ ch(?=ˈ?[aei])=ʃ ch=k ck(?=V)=kː ck=k
            g(?=ˈ[eiyäö])=j gj=j ^hj=j ^lj=j ^dj=j (?<=[lr])g$=j ngt=ŋt ng=ŋ nk=ŋk gn(?=V|$|s)=ŋn igt=ɪkt ig(?=V|$|h)=ɪɡ
            örs=œʂ rs(?!k)=ʂ (?<=[åoöe]|ˈo)rt=t gt=kt (?<=a)gs$=ks (?<=d|t)ag(?=$|en|ar)=ɑːɡ (?<=f)ör(?=$|C)=øːr skilt=sxɪlt
            ^be(?=.+ˈ)=bə ^ge(?=.+ˈ)=jə
            (?<=[ˈˌ])å(?=tt)=ɔ (?<=[ˈˌ])a(?=C?V|C?$|rn)=ɑː (?<=[ˈˌ])e(?=C?V|C?$)=eː (?<=[ˈˌ])i(?=C?V|C?$)=iː (?<=[ˈˌ])o(?=C?V|C?$|rd|rn)=uː (?<=[ˈˌ])u(?=C?V|C?$)=ʉ
            (?<=[ˈˌ])y(?=C?V|C?$)=yː (?<=[ˈˌ])å(?=C?V|C?$|ld|rt|rd)=oː (?<=[ˈˌ])ä(?=C?V|C?$)=ɛː (?<=[ˈˌ])ö(?=C?V|C?$|kt)=øː é=eː
            (?<=ˈ.+)e(?=[rnltmsd]*$|C+(?:a|e|ar|en|er)?$)=ə (?<=ˈ.+)i(?=t$)=iː (?<=ˈ.+)o(?=$|r$)=uː (?<=ˈ.+)å=oː i$=iː y$=yː
            a=a e=ɛ i=ɪ o=ɔ u=ø y=y å=ɔ ä=ɛ ö=œ
            tt(?=V)=tː tt=t kk(?=V)=kː kk=k pp=p bb=b dd=d ff=f gg=ɡ ll=l mm=m nn=n rr=r ss=s zz=ʦ
            c(?=[ˈˌ]?[eiyäö])=s c=k qu=kv ph=f th=t
            b=b d=d f=f g=ɡ h=h j=j k=k l=l m=m n=n p=p q=k r=r s=s t=t v=v w=v x=ks z=s
            """,
        unstressed: """
            jag är det att du en på i han var vi till hon den och med kan om som vad min av ni de din ska man hans sin än åt mot er er vid vår bör då
            """,
        weaklyStressed: """
            någon hade skulle eller borde kunde mina hennes något ville några sina våra dina era brukade
            """,
        words: """
            jag=jɑːɡ är=ɛːr det=deːt att=at inte=ˈɪntɛ du=dʉ en=ɛn på=poː har=hɑːr i=iː han=han var=vɑːr vi=viː för=føːr mig=mˈɛj till=tɪl hon=hʊn den=dɛn ett=ˈɛt och=ɔk med=meːd
            kan=kan om=ɔm dig=dˈɛj som=sɔm vad=vɑːd min=mɪn av=ɑːv sig=sˈɛj ni=niː de=deː din=dɪn ska=skɑː man=man hans=hans sin=sɪn vill=vɪl kommer=kˈɔmər så=sˈoː mycket=mˈykət
            honom=hˈɔnɔm måste=mˈɔstə hade=hˌadɛ borde=bˌuːrdɛ skulle=skˌølə kunde=kˌøndə ville=vˌɪlə någon=nˌoːɡɔn något=nˌoːɡɔt några=nˌoːɡra någonting=nˈoːɡɔntˌɪŋ från=froːn upp=ˈøp
            kom=kˈɔm många=mˈɔŋa kunna=kˈøna dem=dˈɛm mitt=mɪt ditt=dɪt sitt=sɪt hem=hˈɛm vem=vˈɛm igen=ˈiːjən än=ɛn men=mˈɛn säga=sˈɛja säger=sˈɛjər säg=sˈɛj sa=sˈa
            också=ˈɔksoː engelska=ˈɛŋəlskˌa väldigt=vˈɛldɪkt morgon=mˈɔrɡɔn gjorde=jˈuːrdə gjort=jˈuːrt tåget=tˈoːɡət ont=ˈʊnt son=sˈoːn kanske=kˈansxə problem=prɔblˈeːm er=eːr
            familj=famˈɪlj emot=ɛmˈuːt själv=sxˈɛlv svårt=svˈoːt förstår=fˈœʂtoːr precis=prəsˈiːs polisen=pɔlˈiːsən tv=tˌeːvˈeː vår=voːr in=ˈɪn hos=hˈuːs bok=bˈuːk
            fem=fˈɛm sent=sˈeːnt helt=hˈeːlt stor=stˈuːr stort=stˈuːrt fort=fˈuːt igår=ˈiːɡoːr idag=ˈɪdˌɑːɡ alltid=ˈaltiːd tillbaka=tˈɪlbɑːkˌa boston=bˈuːstuːn läst=lˈɛːst snart=snˈɑːt
            maria=marˈiːa fram=frˈam genom=jˈeːnɔm rum=rˈøm dum=dˈøm glöm=ɡlˈœm sägs=sˈɛjs egentligen=ˈɛjəntlˌɪɡən inom=ˈɪnɔm åt=ˈoːt gång=ɡˈɔŋ gången=ɡˈɔŋən lång=lˈɔŋ långa=lˈɔŋa hålla=hˈɔla sanningen=sˈanɪŋən tom=tˈʊm mot=muːt då=doː vid=viːd år=ˈoːr sverige=svˈɛrjə skor=skˈuːr kul=kˈʉl
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new SwedishNumbers(),
        DecimalComma = "komma",
        DecimalPoint = "punkt",
        Minus = "minus",
        Percent = "procent",
        Range = "till",
        Fraction = "genom",
        And = "och",
        Plus = "plus",
        EqualTo = "är lika med",
        At = "snabel-a",
        Link = "länk",
        FullHour = "{0}",
        HasOrdinalDays = true,
        Months = "januari februari mars april maj juni juli augusti september oktober november december",
        Abbreviations = """
            dr=doktor prof=professor nr=nummer kl=klockan ca=cirka tel=telefon osv=och_så_vidare dvs=det_vill_säga
            """,
        Units = """
            ₺=lira TL=lira $=dollar USD=dollar €=euro EUR=euro £=pund kr=krona kg=kilo g=gram mg=milligram km=kilometer m=meter
            cm=centimeter mm=millimeter l=liter L=liter ml=milliliter GB=gigabyte MB=megabyte °C=grader °=grader
            km/h=kilometer_i_timmen
            """,
        UnitPlurals = "kr=kronor",
        OneBeforeUnit = "en",
        LetterNames = """
            A=a B=be C=se D=de E=e F=eff G=ge H=hå I=i J=ji K=kå L=ell M=emm N=enn O=o P=pe Q=ku R=ärr S=ess T=te U=u V=ve W=dubbelve
            X=eks Y=y Z=säta Å=å Ä=ä Ö=ö
            """,
        Vowels = "AEIOUYÅÄÖ",
    };

    protected override int[] FindNuclei(string word) => [.. Nucleus().Matches(word).Select(m => m.Index)];

    protected override int FindStressed(string word, int[] nuclei)
    {
        if (nuclei.Length < 2)
        {
            return nuclei.Length - 1;
        }

        if (LateStress().Match(word) is { Success: true } ending)
        {
            return Array.FindIndex(nuclei, n => n >= ending.Index);
        }

        return UnstressedPrefix().IsMatch(word) ? 1 : 0;
    }

    protected override IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed) => [];

    [GeneratedRegex("[aeiouyåäöé]")]
    private static partial Regex Nucleus();

    [GeneratedRegex("(?<=[aeiouyåäö].*)(?:[ts]ion(?:en|er)?|er(?:ar|ade|at|a)|ist(?:en|er)?|ent(?:en|er)?|ant(?:en)?|itet(?:en)?|eri(?:et)?|ik(?:en)?|ell(?:t|a)?|ör(?:en|er)?)$(?<!för|inter.*|(?:und|sent|vack|syst|fröken|bättr|hind|oj|ä|n|k|bliv|skiv|väst|komm|vand|änd|läng|råg|fing|vill).*(?:era|erar|erade|ik|iken|er))")]
    private static partial Regex LateStress();

    [GeneratedRegex("^(?:be|ge)(?=[^aeiouyåäö]+[aeiouyåäö])(?!be(?:r|n|st)?$)(?!ge(?:r|nom|tt?|nast)?$)")]
    private static partial Regex UnstressedPrefix();
}
