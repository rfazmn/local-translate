using System.Globalization;
using System.Text;
using System.Text.Json;

namespace LocalTranslate.Engines.Voices;

internal sealed class EnglishPronouncer : IPronouncer
{
    private const string PauseMarks = ".,!?;:…—";
    private const string VowelSounds = "AIOWYaeiouæɐɑɔəɛɜɪʊʌᵻ";
    private const string StressMarks = "ˈˌ";

    private static readonly HashSet<string> AlwaysSpelled = new(StringComparer.Ordinal) { "AM", "IT", "PM", "UK", "US" };

    private static readonly Dictionary<string, string> WeakForms = WordTable.Parse("""
        a=ɐ an=ɐn and=ænd of=ʌv is=ɪz it=ɪt was=wʌz for=fɔɹ am=ɐm i=ˌI you=ju are=ɑɹ my=mI he=hi has=hæz she=ʃi had=hæd been=bɪn
        with=wɪð them=ðˌɛm they=ðA we=wi will=wɪl if=ɪf this=ðɪs what=wˌʌt or=ɔɹ not=nˌɑt who=hˌu can=kæn me=mˌi his=hˌɪz her=hɜɹ
        were=wɜɹ at=æt their=ðˌɛɹ on=ˌɔn by=bI would=wʊd some=sˌʌm be=bi as=æz our=ˌWəɹ him=hˌɪm from=fɹˌʌm should=ʃˌʊd but=bˌʌt
        so=sˌO have=hæv your=jʊɹ how=hˌW when=wˌɛn i'll=ˌIl i'm=ˌIm it's=ˌɪts we're=wˌɪɹ than=ðən because=bəkˈʌz there=ðɛɹ
        """);

    private static readonly Dictionary<char, string> LetterNames = WordTable.ParseLetters("""
        A=ˈA B=bˈi C=sˈi D=dˈi E=ˈi F=ˈɛf G=ʤˈi H=ˈAʧ I=ˈI J=ʤˈA K=kˈA L=ˈɛl M=ˈɛm N=ˈɛn O=ˈO P=pˈi Q=kjˈu R=ˈɑɹ S=ˈɛs T=tˈi U=jˈu
        V=vˈi W=dˈʌbᵊlju X=ˈɛks Y=wˈI Z=zˈi
        """);

    private static readonly Dictionary<char, string> PlainLetters = WordTable.ParseLetters("""
        ı=i ø=o Ø=O ß=ss æ=ae Æ=AE œ=oe Œ=OE ł=l Ł=L đ=d Đ=D ş=sh Ş=Sh ç=ch Ç=Ch
        """);

    private readonly Dictionary<string, string> _words;
    private readonly SpellingModel _spelling;

    public EnglishPronouncer(string directory)
    {
        using (var stream = File.OpenRead(Path.Combine(directory, KittenFiles.EnglishWords)))
        {
            _words = JsonSerializer.Deserialize(stream, VoiceJsonContext.Default.DictionaryStringString)!;
        }

        _spelling = new SpellingModel(Path.Combine(directory, KittenFiles.SpellingConfig), Path.Combine(directory, KittenFiles.SpellingWeights));
    }

    public string Pronounce(string text)
    {
        var spoken = ToPlainLetters(EnglishText.Spell(text));
        var hasSmallLetters = spoken.Any(char.IsLower);
        var parts = new List<(string Text, bool IsWord)>();
        for (var i = 0; i < spoken.Length; i++)
        {
            if (char.IsAsciiLetter(spoken[i]))
            {
                var end = i;
                while (end < spoken.Length && (char.IsAsciiLetter(spoken[end])
                    || (spoken[end] is '\'' or '-' && end + 1 < spoken.Length && char.IsAsciiLetter(spoken[end + 1]))))
                {
                    end++;
                }

                parts.Add((spoken[i..end], true));
                i = end - 1;
            }
            else
            {
                parts.Add((PauseMarks.Contains(spoken[i], StringComparison.Ordinal) ? spoken[i].ToString() : " ", false));
            }
        }

        var result = new StringBuilder();
        var next = "";
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            var (part, isWord) = parts[i];
            if (isWord)
            {
                next = PronounceWord(part, next, hasSmallLetters);
                result.Insert(0, next);
            }
            else if (part != " ")
            {
                next = "";
                result.Insert(0, part);
            }
            else if (result.Length > 0 && result[0] != ' ' && !PauseMarks.Contains(result[0], StringComparison.Ordinal))
            {
                result.Insert(0, part);
            }
        }

        return result.ToString().Trim();
    }

    private string PronounceWord(string word, string next, bool hasSmallLetters)
    {
        var lower = word.ToLowerInvariant();
        var isBeforeVowel = next.TrimStart([.. StressMarks]) is { Length: > 0 } sound && VowelSounds.Contains(sound[0], StringComparison.Ordinal);
        switch (lower)
        {
            case "the":
                return isBeforeVowel ? "ði" : "ðə";
            case "to":
                return isBeforeVowel ? "tʊ" : "tə";
        }

        if (word.Length == 1 && word != "I" && lower != "a")
        {
            return LetterNames[char.ToUpperInvariant(word[0])];
        }

        var isCapitals = hasSmallLetters && word.Length > 1 && word.All(char.IsAsciiLetterUpper);
        if ((isCapitals && AlwaysSpelled.Contains(word)) || (word.All(char.IsAsciiLetter) && !lower.Any(c => "aeiouy".Contains(c, StringComparison.Ordinal)) && Find(lower) is null))
        {
            return SpellOut(word.ToUpperInvariant());
        }

        if (!isCapitals && WeakForms.TryGetValue(lower, out var weak))
        {
            return weak;
        }

        return Find(lower) ?? (isCapitals ? SpellOut(word) : string.Join(' ', lower.Split('-').Select(p => Find(p) ?? _spelling.Guess(p))));
    }

    private string? Find(string word)
    {
        if (_words.TryGetValue(word, out var known))
        {
            return known;
        }

        return word.EndsWith("'s", StringComparison.Ordinal) && _words.TryGetValue(word[..^2], out var owner) ? owner + PossessiveEnding(owner[^1]) : null;
    }

    private static string PossessiveEnding(char last) => last switch
    {
        'p' or 't' or 'k' or 'f' or 'θ' => "s",
        's' or 'z' or 'ʃ' or 'ʒ' or 'ʧ' or 'ʤ' => "ᵻz",
        _ => "z",
    };

    private static string SpellOut(string word) => string.Concat(word.Select((c, i) =>
        i == word.Length - 1 ? LetterNames[c] : LetterNames[c].Replace('ˈ', 'ˌ')));

    private static string ToPlainLetters(string text)
    {
        var plain = new StringBuilder();
        foreach (var c in text)
        {
            plain.Append(PlainLetters.TryGetValue(c, out var letters) ? letters : c.ToString());
        }

        return string.Concat(plain.ToString().Normalize(NormalizationForm.FormKD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    }
}
