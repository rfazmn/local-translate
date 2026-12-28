using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class FrenchPronouncer() : RulePronouncer(Profile, Rules)
{
    private static readonly PronunciationRules Rules = new(
        letters: "abcdefghijklmnopqrstuvwxyzàâæçéèêëîïôœùûüÿ'",
        vowels: "aeiouyàâæéèêëîïôœùûüÿ",
        rules: """
            '=
            aill(?=V|e)=aj eill(?=V)=ɛj euill(?=V)=œj ouill(?=V)=uj ails?$=aj eils?$=ɛj [eu]+ils?$=œj tion=sjɔ̃ (?<=V)tie$=si (?<=a)tient=sjɑ̃ stion=stjɔ̃
            (?<=[aeou])ille(?:s|nt)?$=j ille(?:s|nt)?$=ij (?<=[aeou])ill(?=V)=j ill(?=V)=ij (?<=[aeu])il$=j (?<=[aeu])ils$=j
            sch=ʃ ch(?=[lr])=k ch=ʃ gn=ɲ ph=f th=t qu=k q=k cqu=k
            cc(?=[eiéèêyî])=ks c(?=[eiéèêyîœ])=s sc(?=[eiéèêyî])=s ç=s ck=k cc=k ct$=kt c=k
            gu(?=[eiéèêyî])=ɡ g(?=[eiéèêyî])e(?=[aoâôu])=ʒ g(?=[eiéèêyî])=ʒ ge(?=[aoâô])=ʒ gg=ɡ g$= gt$= g=ɡ j=ʒ
            eaux?$=o eaux?=o aux?$=o aul?t$=o au=o œu(?=r|f|v|l|n)=œ œu=ø œ=e
            oin(?=C|$)=wɛ̃ oy(?=V)=waj oi=wa oî=wa ou(?=[aeiéèêo](?!$|s$|nt$))=w où=u oû=u ou=u
            [ae]in(?![aeiouyéèêhn])=ɛ̃ aim(?![aeiouyéèêhm])=ɛ̃ ien(?=$|s$|t$|d)=jɛ̃ yen(?=$|s$)=jɛ̃ éen(?=$|s$)=eɛ̃
            [iy]n(?![aeiouyéèêhnîô])=ɛ̃ [iy]m(?=[pb])=ɛ̃ um$=ɔm un(?=$|[bcdfgjklpqrstvz])=œ̃ um(?=[pb])=œ̃
            emm(?=e|ent$)=am ent$=ɑ̃ ents$=ɑ̃ [ae]n(?![aeiouyéèêhnâîô])=ɑ̃ [ae]m(?=[pb])=ɑ̃ on(?![aeiouyéèêhnô])=ɔ̃ om(?=[pb]|pt|$)=ɔ̃
            ay(?=V)=ɛj ai(?=e?s?$|t$|ent$|x$)=ɛ ai=ɛ aî=ɛ ei=ɛ ay=ɛ ey=ɛ
            eux?$=ø eut$=ø eus(?=[eé])=øz eu(?=r|l|v|f|n|p|bl|i)=œ eû=y eu=ø
            er$=e ers$=e ez$=e ed$=e eds$=e et$=ɛ ets$=ɛ é=e è=ɛ ê=ɛ ë=ɛ
            ^e(?=[lmn]n?C|ff|ss|ll|rr|tt)=e e(?=([bcdfgklmnprst])\1)=ɛ e(?=[bcdfgklmnpqrst][bcdfghjkmnpqstvxz])=ɛ ex(?=V)=ɛɡz ex=ɛks e(?=[lrcf]$)=ɛ e(?=[xz])=ɛ
            (?<=V)e(?:s|nt)?$= (?<=[aeiouyéèêïîâôàûœ](?:[bcdfgjklmnpqrstvz]|ch|gn|ll|tt|nn|mm|ss|rt|nt))e(?=[mnrvtl][aeiouéèêàâîôûy])= (?<=^[^aeiouyàâæéèêëîïôœùûü]+)e$=ə e(?:s|nt)?$= e(?=C[aeiouyéèêâîôûàœ])=ə e(?=[bcdfgptv][rl])=ə e=ɛ
            oui=wi ui=yi uy=yi uë=y (?<=[qg])ue$= ue$=y û=y ù=u ü=y u=y
            i(?=[aeoéèêàâôu](?!$|s$|nt$))=j i(?=[éaoo])=j ï=i î=i ie$=i i=i y(?=V)=j y=i ÿ=i
            à=a â=ɑ a=a ô=o o(?=s[ei]|$|[tsp]s?$)=o o(?=[bcdfgjlmnpqrstv][aiouéèêyâôàû])=o o=ɔ
            ss=s (?<=V)s(?=V)=z (?<=V)x(?=[iè])=z x$= x=ks s$= t$= ts$= d$= ds$= p$= ps$= z$= ff=f ll=l mm=m nn=n pp=p rr=ʁ tt=t bb=b dd=d
            b=b d=d f=f h= k=k l=l m=m n=n p=p r=ʁ s=s t=t v=v w=w z=z
            """,
        unstressed: """
            de je la le il à ne pas a que les est tu une un en elle pour ce vous nous j'ai des dans du et c'est se me qui au o sur cette ils te plus mon ça sa qu'il y n'est elles on
            votre son comme ses tout n'ai par m'a très où ma n'y faut n'a leur notre êtes sans es s'est ta mais ou toutes qu'elle ces sommes trop vos quel cet ai mes qu'ils d'un ton
            chaque quand tous c'était s'il aux chez tes quelle nos entre leurs vers car sous contre l'a t'a d'une es as
            """,
        weaklyStressed: """
            avec suis beaucoup lui encore quelque cela rien assez toujours pourquoi avant jamais aussi mieux comment presque ceci loin alors lorsque sois soit autour
            """,
        words: """
            est=ɛ les=le des=de mes=me tes=te ses=se ces=se et=e es=ɛ de=də je=ʒə le=lə ne=nə que=kə ce=sə se=sə me=mə te=tə qui=ki eu=y eue=y eut=y ai=e j'ai=ʒe n'ai=ne plus=ply tous=tus
            suis=syˌi sont=sˈɔ̃ ont=ˈɔ̃t êtes=ɛt femme=fˈam femmes=fˈam monsieur=məsjˈø fils=fˈis ville=vˈil villes=vˈil mille=mˈil tranquille=tʁɑ̃kˈil hier=jˈɛʁ mer=mˈɛʁ cher=ʃˈɛʁ fer=fˈɛʁ
            hiver=ivˈɛʁ enfer=ɑ̃fˈɛʁ aujourd'hui=oʒuʁdyˈi elle=ɛl elles=ɛl quel=kɛl quelle=kɛl notre=notʁ votre=votʁ nos=no vos=vo autre=ˈotʁ autres=ˈotʁ d'autre=dotʁ œil=ˈœj yeux=jˈø
            pays=peˈi examen=ɛɡzamˈɛ̃ bus=bˈys gens=ʒˈɑ̃ six=sˈis dix=dˈis sept=sˈɛt huit=ˈyit neuf=nˈœf un=œ̃ une=yn dans=dɑ̃ temps=tˈɑ̃ longtemps=lɔ̃tˈɑ̃ corps=kˈɔʁ second=səɡˈɔ̃
            quelque=kˌɛlkə quelques=kˌɛlkə très=tʁɛ mais=mɛ aux=o tout=tu est-ce=ɛs chaque=ʃak maintenant=mɛ̃tnˈɑ̃ fait=fˈɛ fais=fˈɛ faisait=fəzˈɛ sais=sˈɛ dû=dˈyː août=ˈut avec=avˌɛk
            donc=dˈɔ̃k doigt=dwˈa vingt=vˈɛ̃ cents=sˈɑ̃ parc=pˈaʁk sud=sˈyd ouest=wˈɛst est-il=ɛtˈil aiment=ˈɛm dorment=dˈɔʁm forment=fˈɔʁm ferment=fˈɛʁm confirment=kɔ̃fˈiʁm nomment=nˈɔm fument=fˈym consomment=kɔ̃sˈɔm
            vient=vjˈɛ̃ viens=vjˈɛ̃ tient=tjˈɛ̃ tiens=tjˈɛ̃ tom=tˈɔm ça=sa oui=wˈi chose=ʃˈɔz choses=ʃˈɔz lorsque=lˌɔʁskə presque=pʁˌɛskə puisque=pɥˌiskə gentil=ʒɑ̃tˈi direct=diʁˈɛkt automne=otˈɔn net=nˈɛt gaz=ɡˈaz os=ˈɔs sens=sˈɑ̃s jus=ʒˈy
            """);

    internal static SpeechProfile Profile { get; } = new()
    {
        Numbers = new FrenchNumbers(),
        DecimalComma = "virgule",
        DecimalPoint = "point",
        Minus = "moins",
        Percent = "pour cent",
        Range = "à",
        Fraction = "sur",
        And = "et",
        Plus = "plus",
        EqualTo = "égal",
        At = "arobase",
        Link = "lien",
        FullHour = "{0} heures",
        HourAndMinutes = "{0} heures {1}",
        Months = "janvier février mars avril mai juin juillet août septembre octobre novembre décembre",
        Abbreviations = """
            m=monsieur mme=madame mlle=mademoiselle dr=docteur prof=professeur etc=et_cétéra tél=téléphone env=environ av=avenue
            st=saint
            """,
        Units = """
            ₺=livre_turque TL=livre_turque $=dollar USD=dollar €=euro EUR=euro £=livre kg=kilo g=gramme mg=milligramme km=kilomètre
            m=mètre cm=centimètre mm=millimètre l=litre L=litre ml=millilitre GB=gigaoctet MB=mégaoctet °C=degré °=degré
            km/h=kilomètre_heure
            """,
        LetterNames = """
            A=a B=bé C=cé D=dé E=eu F=èfe G=gé H=ache I=i J=ji K=ka L=elle M=ème N=ène O=o P=pé Q=cu R=ère S=esse T=té U=u V=vé
            W=double-vé X=ixe Y=igrec Z=zède
            """,
    };

    private static readonly HashSet<string> SoundedEnt = new([.. """
        argent vent cent souvent dent content présent accident président récent différent client patient parent talent urgent intelligent absent excellent violent
        prudent innocent évident serpent continent lent vient tient parvient devient revient incident agent étudiant fréquent transparent permanent équivalent précédent suivent-t compétent
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)], StringComparer.Ordinal);

    protected override string PronounceWord(string word)
    {
        if (Elision().Match(word) is { Success: true } elision && !Rules.Words.ContainsKey(word))
        {
            var start = elision.Groups[1].Value;
            return (start.EndsWith("qu", StringComparison.Ordinal) ? Rules.Sounds.Apply(start) : start == "j" ? "ʒ" : start == "c" ? "s" : start) + PronounceWord(elision.Groups[2].Value);
        }

        var isVerb = word.Length > 4 && word.EndsWith("ent", StringComparison.Ordinal) && !word.EndsWith("ment", StringComparison.Ordinal)
            && !SoundedEnt.Contains(word);
        var sounds = base.PronounceWord(isVerb ? word[..^3] + "e" : word);
        return Rules.Unstressed.Contains(word) || sounds.Contains(LetterRules.Stress, StringComparison.Ordinal) || sounds.Contains(LetterRules.WeakStress, StringComparison.Ordinal)
            ? sounds
            : LastVowel().Replace(sounds, (Rules.WeaklyStressed.Contains(word) ? LetterRules.WeakStress : LetterRules.Stress) + "$0", 1);
    }

    protected override int FindStressed(string word, int[] nuclei) => -1;

    protected override string Finish(string phonemes) =>
        LinkedT().Replace(LinkedN().Replace(LinkedZ().Replace(phonemes, "$0z"), "$0n"), "$0t");

    [GeneratedRegex("^([cjldnmts]|(?:jus|lors|puis|quel)?qu)'(.+)$")]
    private static partial Regex Elision();

    [GeneratedRegex("[aeiouyøœɛɔɑ](?=[^aeiouyøœɛɔɑ]*$)")]
    private static partial Regex LastVowel();

    [GeneratedRegex("(?<=^| )(?:le|de|me|te|se|nu|vu|no|vo|dɑ̃|tʁɛ|ʃe|o|dˈø|pa|syˌi|ply|plyzjˈœʁ)(?= [ˈˌ]?[aeiouyøœɛɔɑ])")]
    private static partial Regex LinkedZ();

    [GeneratedRegex("(?<=^| )(?:œ̃|ɔ̃|mɔ̃|tɔ̃|sɔ̃|ɑ̃|bˈɔ̃)(?= [ˈˌ]?[aeiouyøœɛɔɑ])")]
    private static partial Regex LinkedN();

    [GeneratedRegex("(?<=^| )(?:ɛ|sɛ|nɛ|tu|sˈɔ̃|kɑ̃|setˈɛ|etˈɛ)(?= [ˈˌ]?[aeiouyøœɛɔɑ])")]
    private static partial Regex LinkedT();
}
