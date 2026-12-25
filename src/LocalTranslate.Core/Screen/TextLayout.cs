using System.Text;

namespace LocalTranslate.Core.Screen;

public static class TextLayout
{
    private const double ParagraphGap = 0.9;
    private const double ItemGap = 0.55;
    private const double SameRow = 0.5;
    private const double SizeChange = 1.4;

    public static string Join(IReadOnlyList<TextLine> lines)
    {
        var rows = JoinRows([.. lines.Where(l => !string.IsNullOrWhiteSpace(l.Text))]);
        var isList = rows.TrueForAll(r => !char.IsLower(r.Text.TrimStart()[0]));
        var text = new StringBuilder();
        for (var i = 0; i < rows.Count; i++)
        {
            if (i > 0)
            {
                text.Append(Separator(rows[i - 1], rows[i], rows.Max(r => r.Width), isList));
            }

            text.Append(rows[i].Text.Trim());
        }

        return text.ToString();
    }

    private static string Separator(TextLine previous, TextLine next, double width, bool isList)
    {
        var height = Math.Min(previous.Height, next.Height);
        var gap = next.Top - previous.Bottom;
        var isOtherBlock = gap > height * ParagraphGap || gap < -height || Math.Max(previous.Height, next.Height) > height * SizeChange;
        if (isOtherBlock)
        {
            return "\n\n";
        }

        var firstWord = next.Width * next.Text.Split(' ')[0].Length / next.Text.Length;
        var hadRoom = previous.Width + firstWord + (height / 2) < width;
        return isList || hadRoom || gap > height * ItemGap || EndsSentence(previous.Text) ? "\n" : " ";
    }

    private static bool EndsSentence(string text) => text.TrimEnd() is [.., '.' or '!' or '?' or ':' or '…'];

    private static List<TextLine> JoinRows(TextLine[] lines)
    {
        var rows = new List<TextLine>();
        foreach (var line in lines)
        {
            if (rows.Count > 0 && IsSameRow(rows[^1], line))
            {
                var row = rows[^1];
                var top = Math.Min(row.Top, line.Top);
                rows[^1] = new TextLine($"{row.Text} {line.Text}", row.Left, top, line.Left + line.Width - row.Left, Math.Max(row.Bottom, line.Bottom) - top);
            }
            else
            {
                rows.Add(line);
            }
        }

        return rows;
    }

    private static bool IsSameRow(TextLine first, TextLine second)
    {
        var overlap = Math.Min(first.Bottom, second.Bottom) - Math.Max(first.Top, second.Top);
        var distance = second.Left - (first.Left + first.Width);
        var height = Math.Min(first.Height, second.Height);
        return overlap > height * SameRow && distance > 0 && distance < height * 2;
    }
}
