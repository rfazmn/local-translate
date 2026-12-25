using System.Text;
using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

public static partial class TextSegmenter
{
    public const int MaxSegmentLength = 500;

    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "mr", "mrs", "ms", "dr", "prof", "st", "vs", "etc", "inc", "ltd", "no", "fig", "e.g", "i.e", "jr", "sr", "approx",
        "vb", "vs", "örn", "bkz", "doç", "sn", "av", "şti", "cad", "sok", "yy", "m.ö", "m.s",
        "z.b", "d.h", "u.a", "o.ä", "bzw", "ca", "vgl", "nr", "str", "abs", "inkl", "ggf", "evtl", "hr", "fr",
        "mme", "mlle", "p.ex", "env", "av.j.-c", "apr.j.-c",
        "sra", "srta", "dra", "ud", "uds", "pág", "p.ej", "ee.uu", "exmo", "exma",
        "sig", "sigg", "dott", "ing", "avv", "p.es", "ecc",
        "bijv", "dhr", "mevr", "o.a", "d.w.z", "blz", "т.е", "напр", "ул",
        "t.ex", "bl.a", "m.m", "dvs", "kl", "tel", "f.eks", "osv", "esim", "ks", "mm", "jne", "eaa",
        "např", "tzv", "tj", "atd", "apod", "hod", "tř", "pl", "kb", "ún", "stb", "ill", "грн", "див", "тис", "вул", "dll", "dsb", "jl", "jln",
    };

    private static readonly HashSet<string> LanguagesWithOrdinalDots = new(StringComparer.Ordinal) { "cs", "da", "de", "fi", "hu", "tr" };

    public static IReadOnlyList<TextSegment> Split(string text, string language = "", bool keepLines = false)
    {
        var segments = new List<TextSegment>();
        var written = text.ReplaceLineEndings("\n").Split('\n');
        var lines = keepLines ? [.. written] : JoinWrappedLines(written);
        var isNumbered = lines.Count(l => NumberedItem().IsMatch(l)) > 1;
        for (var i = 0; i < lines.Count; i++)
        {
            var newline = i < lines.Count - 1 ? "\n" : "";
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                segments.Add(new TextSegment("", newline));
                continue;
            }

            var start = Math.Max(Bullet().Match(line).Length, isNumbered ? NumberedItem().Match(line).Length : 0);
            if (start > 0)
            {
                segments.Add(new TextSegment("", line[..start]));
            }

            SplitLine(line[start..].Trim(), newline, LanguagesWithOrdinalDots.Contains(language), segments);
        }

        return segments;
    }

    [GeneratedRegex(@"^\s*(?:[-–—*•·▪◦]\s+(?=\S))?")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"^\s*(?:\d{1,3}|\p{L})[.)]\s+(?=\S)")]
    private static partial Regex NumberedItem();

    private static List<string> JoinWrappedLines(string[] lines)
    {
        var joined = new List<string>();
        foreach (var line in lines)
        {
            if (joined.Count > 0 && IsWrapped(joined[^1], line))
            {
                var previous = joined[^1].TrimEnd();
                joined[^1] = previous.Length > 1 && previous[^1] == '-' && char.IsLetter(previous[^2])
                    ? previous[..^1] + line.TrimStart()
                    : previous + " " + line.TrimStart();
            }
            else
            {
                joined.Add(line);
            }
        }

        return joined;
    }

    private static bool IsWrapped(string previous, string next)
    {
        var end = previous.TrimEnd();
        var start = next.TrimStart();
        return end.Length > 0 && start.Length > 0
            && char.IsLower(start[0])
            && (char.IsLetterOrDigit(end[^1]) || end[^1] is ',' or ';' or '-' or ')' or '"' or '”' or '\'' or '’');
    }

    private static void SplitLine(string line, string newline, bool hasOrdinalDots, List<TextSegment> segments)
    {
        var start = 0;
        for (var i = 0; i < line.Length; i++)
        {
            if (!IsSentenceEnd(line, start, i, hasOrdinalDots, out var next))
            {
                continue;
            }

            AddLimited(line[start..(i + 1)], line[(i + 1)..next], segments);
            start = next;
            i = next - 1;
        }

        AddLimited(line[start..], newline, segments);
    }

    private static bool IsSentenceEnd(string line, int start, int index, bool hasOrdinalDots, out int next)
    {
        next = index + 1;
        if (next >= line.Length || !char.IsWhiteSpace(line[next]))
        {
            return false;
        }

        var mark = index;
        while (mark > start && line[mark] is '"' or '”' or '“' or '»' or '\'' or '’' or ')' or ']')
        {
            mark--;
        }

        if (line[mark] is not ('.' or '!' or '?' or '…'))
        {
            return false;
        }

        while (next < line.Length && char.IsWhiteSpace(line[next]))
        {
            next++;
        }

        if (next >= line.Length)
        {
            return false;
        }

        if (line[mark] != '.')
        {
            return true;
        }

        var following = line[next];
        if (!char.IsUpper(following) && !char.IsDigit(following) && following is not ('"' or '“' or '„' or '«' or '¿' or '¡' or '—' or '\'' or '‘' or '(' or '-' or '•'))
        {
            return false;
        }

        var wordStart = mark;
        while (wordStart > start && !char.IsWhiteSpace(line[wordStart - 1]))
        {
            wordStart--;
        }

        var word = line[wordStart..mark].TrimStart('(', '"', '“');
        var isInitial = word.Length == 1 && char.IsUpper(word[0]);
        var isOrdinal = hasOrdinalDots && word.Length is (1 or 2) && word.All(char.IsAsciiDigit);
        return !isInitial && !isOrdinal && !Abbreviations.Contains(word);
    }

    private static void AddLimited(string sentence, string separator, List<TextSegment> segments)
    {
        while (sentence.Length > MaxSegmentLength)
        {
            var window = sentence.AsSpan(0, MaxSegmentLength);
            var cut = window.LastIndexOfAny(",;:") + 1;
            if (cut < MaxSegmentLength / 2)
            {
                cut = window.LastIndexOf(' ');
            }

            if (cut <= 0)
            {
                cut = char.IsHighSurrogate(sentence[MaxSegmentLength - 1]) ? MaxSegmentLength - 1 : MaxSegmentLength;
            }

            var rest = sentence[cut..];
            segments.Add(new TextSegment(sentence[..cut].TrimEnd(), rest.StartsWith(' ') || sentence[cut - 1] == ' ' ? " " : ""));
            sentence = rest.TrimStart();
        }

        if (sentence.Length > 0)
        {
            segments.Add(new TextSegment(sentence, separator));
        }
    }

    public static string Join(IEnumerable<TextSegment> segments)
    {
        var builder = new StringBuilder();
        foreach (var segment in segments)
        {
            builder.Append(segment.Text).Append(segment.Separator);
        }

        return builder.ToString();
    }
}
