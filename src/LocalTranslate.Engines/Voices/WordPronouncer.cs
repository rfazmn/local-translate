using System.Globalization;
using System.Text;

namespace LocalTranslate.Engines.Voices;

internal abstract class WordPronouncer(SpeechProfile profile, string letters) : IPronouncer
{
    private const string PauseMarks = ".,!?;:…—";

    private readonly SpokenText _text = new(profile);

    public string Pronounce(string text)
    {
        var spoken = _text.Spell(text.Normalize(NormalizationForm.FormC));
        var result = new StringBuilder();
        for (var i = 0; i < spoken.Length; i++)
        {
            var c = spoken[i];
            if (char.IsLetter(c))
            {
                var end = i;
                while (end < spoken.Length && (char.IsLetter(spoken[end]) || (spoken[end] == '\'' && end + 1 < spoken.Length && char.IsLetter(spoken[end + 1]))))
                {
                    end++;
                }

                result.Append(PronounceWord(ToKnownLetters(ToLower(spoken[i..end]))));
                i = end - 1;
            }
            else if (PauseMarks.Contains(c, StringComparison.Ordinal))
            {
                TrimEnd(result).Append(c);
            }
            else if (result.Length > 0 && result[^1] != ' ')
            {
                result.Append(' ');
            }
        }

        return Finish(result.ToString().Trim());
    }

    protected abstract string PronounceWord(string word);

    protected virtual string ToLower(string word) => word.ToLowerInvariant();

    protected virtual string Finish(string phonemes) => phonemes;

    private static StringBuilder TrimEnd(StringBuilder text)
    {
        while (text.Length > 0 && text[^1] == ' ')
        {
            text.Length--;
        }

        return text;
    }

    private string ToKnownLetters(string word)
    {
        var known = new StringBuilder();
        foreach (var c in word)
        {
            if (letters.Contains(c, StringComparison.Ordinal))
            {
                known.Append(c);
            }
            else
            {
                known.Append([.. c.ToString().Normalize(NormalizationForm.FormKD)
                    .Where(p => CharUnicodeInfo.GetUnicodeCategory(p) != UnicodeCategory.NonSpacingMark && letters.Contains(p, StringComparison.Ordinal))]);
            }
        }

        return known.ToString();
    }
}
