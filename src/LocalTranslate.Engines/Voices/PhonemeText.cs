namespace LocalTranslate.Engines.Voices;

internal static class PhonemeText
{
    private const string PauseMarks = ".!?;:,";

    public static IEnumerable<string> Split(string phonemes, int maxLength)
    {
        var rest = phonemes.Trim();
        while (rest.Length > maxLength)
        {
            var cut = LastPause(rest, maxLength);
            yield return rest[..cut].TrimEnd();
            rest = rest[cut..].TrimStart();
        }

        if (rest.Length > 0)
        {
            yield return rest;
        }
    }

    private static int LastPause(string text, int maxLength)
    {
        for (var i = maxLength - 1; i > maxLength / 2; i--)
        {
            if (text[i] == ' ' && PauseMarks.Contains(text[i - 1], StringComparison.Ordinal))
            {
                return i;
            }
        }

        var space = text.LastIndexOf(' ', maxLength - 1);
        return space > 0 ? space : maxLength;
    }
}
