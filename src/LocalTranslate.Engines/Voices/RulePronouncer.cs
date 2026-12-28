using System.Text;

namespace LocalTranslate.Engines.Voices;

internal abstract class RulePronouncer(SpeechProfile profile, PronunciationRules rules) : WordPronouncer(profile, rules.Letters)
{
    protected override string PronounceWord(string word)
    {
        if (rules.Words.TryGetValue(word, out var known))
        {
            return known;
        }

        var nuclei = FindNuclei(word);
        var stressed = rules.Unstressed.Contains(word) ? -1 : FindStressed(word, nuclei);
        var sounds = rules.Sounds.Apply(stressed < 0 ? word : MarkStress(word, nuclei, stressed));
        return rules.WeaklyStressed.Contains(word) ? sounds.Replace(LetterRules.Stress, LetterRules.WeakStress) : sounds;
    }

    protected virtual int[] FindNuclei(string word) =>
        [.. Enumerable.Range(0, word.Length).Where(i => rules.Vowels.Contains(word[i], StringComparison.Ordinal))];

    protected abstract int FindStressed(string word, int[] nuclei);

    protected virtual IEnumerable<int> FindWeaklyStressed(string word, int[] nuclei, int stressed)
    {
        for (var weak = stressed - 2; weak >= 0; weak -= 2)
        {
            yield return weak;
        }
    }

    protected static int FindAccent(string word, int[] nuclei, string accents) =>
        Array.FindIndex(nuclei, n => accents.Contains(word[n], StringComparison.Ordinal));

    private string MarkStress(string word, int[] nuclei, int stressed)
    {
        var marked = new StringBuilder(word);
        var marks = FindWeaklyStressed(word, nuclei, stressed).Select(weak => (nuclei[weak], LetterRules.WeakStress)).Append((nuclei[stressed], LetterRules.Stress));
        foreach (var (position, mark) in marks.OrderByDescending(m => m.Item1))
        {
            marked.Insert(position, mark);
        }

        return marked.ToString();
    }
}
