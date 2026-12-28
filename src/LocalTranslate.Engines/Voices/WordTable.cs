namespace LocalTranslate.Engines.Voices;

internal static class WordTable
{
    public static Dictionary<string, string> Parse(string pairs, StringComparer? comparer = null) =>
        Split(pairs).ToDictionary(p => p.Key, p => p.Value.Replace('_', ' '), comparer ?? StringComparer.Ordinal);

    public static Dictionary<char, string> ParseLetters(string pairs) => Split(pairs).ToDictionary(p => p.Key[0], p => p.Value);

    private static IEnumerable<(string Key, string Value)> Split(string pairs) =>
        pairs.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=') is [var key, var value]
            ? (key, value)
            : throw new FormatException($"'{p}' is not an entry like 'key=value'."));
}
