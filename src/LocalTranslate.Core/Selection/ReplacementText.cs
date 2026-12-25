namespace LocalTranslate.Core.Selection;

public static class ReplacementText
{
    public static string Compose(string original, string translation)
    {
        var start = original.Length - original.TrimStart().Length;
        var end = original.TrimEnd().Length;
        return end <= start ? original : original[..start] + translation.Trim() + original[end..];
    }

    public static bool LooksLikeCopiedLine(string text)
    {
        var line = text.TrimEnd('\r', '\n');
        return line.Length < text.Length && !line.AsSpan().ContainsAny('\r', '\n');
    }
}
