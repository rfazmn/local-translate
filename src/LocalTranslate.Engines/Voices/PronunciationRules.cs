namespace LocalTranslate.Engines.Voices;

internal sealed class PronunciationRules(string letters, string vowels, string rules, string unstressed, string weaklyStressed, string words = "")
{
    public string Letters => letters;
    public string Vowels => vowels;
    public LetterRules Sounds { get; } = LetterRules.Parse(vowels, rules);
    public IReadOnlySet<string> Unstressed { get; } = Split(unstressed);
    public IReadOnlySet<string> WeaklyStressed { get; } = Split(weaklyStressed);
    public IReadOnlyDictionary<string, string> Words { get; } = WordTable.Parse(words);

    private static HashSet<string> Split(string words) => new(words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
}
