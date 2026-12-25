using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

public static partial class ChatWords
{
    private static readonly FrozenDictionary<string, FrozenDictionary<string, string>> Languages = new Dictionary<string, FrozenDictionary<string, string>>
    {
        ["en"] = Parse("""
            u=you, ur=your, r=are, im=I'm, ive=I've, dont=don't, cant=can't, wont=won't, didnt=didn't, doesnt=doesn't, isnt=isn't,
            arent=aren't, wasnt=wasn't, werent=weren't, couldnt=couldn't, wouldnt=wouldn't, shouldnt=shouldn't, havent=haven't,
            hasnt=hasn't, thats=that's, whats=what's, theres=there's, youre=you're, theyre=they're, idk=I don't know, idc=I don't care,
            brb=I'll be right back, btw=by the way, omg=oh my God, omw=I'm on my way, rn=right now, tbh=to be honest, imo=in my opinion,
            imho=in my opinion, nvm=never mind, np=no problem, ty=thank you, tysm=thank you so much, thx=thanks, thnx=thanks, tnx=thanks,
            pls=please, plz=please, gtg=I have to go, ttyl=talk to you later, ikr=I know, jk=just kidding, lmk=let me know, ofc=of course,
            bc=because, cuz=because, coz=because, b4=before, gr8=great, l8r=later, tmrw=tomorrow, tmr=tomorrow, msg=message, ppl=people,
            smth=something, sth=something, abt=about, gn=good night, gm=good morning, sup=what's up, wyd=what are you doing,
            hbu=how about you, ily=I love you, asap=as soon as possible
            """),
        ["tr"] = Parse("""
            slm=selam, mrb=merhaba, nbr=naber, tmm=tamam, tşk=teşekkürler, tsk=teşekkürler, tşkler=teşekkürler, bi=bir, bişey=bir şey,
            bişi=bir şey, bisey=bir şey, bişeyler=bir şeyler, napıyon=ne yapıyorsun, napıyosun=ne yapıyorsun, napıyorsun=ne yapıyorsun,
            napiyosun=ne yapıyorsun, noluyo=ne oluyor, nolur=ne olur, noldu=ne oldu, nolcak=ne olacak, kib=kendine iyi bak,
            gelcem=geleceğim, gitcem=gideceğim, gidicem=gideceğim, yapcam=yapacağım, yapıcam=yapacağım, alcam=alacağım, sorcam=soracağım,
            bakcam=bakacağım, dicem=diyeceğim, geliyom=geliyorum, gidiyom=gidiyorum, yapıyom=yapıyorum, biliyom=biliyorum,
            bilmiyom=bilmiyorum, istiyom=istiyorum, istemiyom=istemiyorum, geliyo=geliyor, gidiyo=gidiyor, oynuyo=oynuyor, knk=kanka,
            cnm=canım, bgn=bugün, yrn=yarın, ltf=lütfen, lütfn=lütfen, msj=mesaj, tlf=telefon, bnm=benim, snn=senin, dk=dakika,
            evt=evet, hyr=hayır, grşrz=görüşürüz, gorusuruz=görüşürüz, cok=çok, guzel=güzel, degil=değil, yarin=yarın, bugun=bugün,
            simdi=şimdi, icin=için, cunku=çünkü, aksam=akşam
            """),
    }.ToFrozenDictionary();

    private static readonly FrozenSet<string> DoubledLetters = """
        all bee been call cool deep fall feel feet food free full good happy hello keep look looks meet moon need really room school see
        seen sleep soon sorry sweet tall tell too week well will yummy bigger better pretty funny
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToFrozenSet();

    public static bool Contains(string word, string language) =>
        Languages.TryGetValue(language, out var words) && words.ContainsKey(word);

    public static string Expand(string text, string language)
    {
        var words = Languages.GetValueOrDefault(language);
        return Word().Replace(text, match =>
        {
            var word = Shorten(match.Value, language);
            return words?.GetValueOrDefault(word) ?? word;
        });
    }

    private static string Shorten(string word, string language)
    {
        if (!Stretched().IsMatch(word) || word.Distinct().Count() == 1)
        {
            return word;
        }

        var doubled = Stretched().Replace(word, "$1$1");
        return language == "en" && DoubledLetters.Contains(doubled) ? doubled : Stretched().Replace(word, "$1");
    }

    private static FrozenDictionary<string, string> Parse(string list) => list
        .Split([',', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(entry => entry.Split('='))
        .ToFrozenDictionary(parts => parts[0], parts => parts[1], StringComparer.Ordinal);

    [GeneratedRegex(@"(?<![\p{L}\p{N}@#/.:_'’-])\p{Ll}[\p{Ll}\d]*(?![\p{L}\p{N}@/_'’-]|\.\p{L})", RegexOptions.CultureInvariant)]
    private static partial Regex Word();

    [GeneratedRegex(@"(\p{L})\1{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex Stretched();
}
