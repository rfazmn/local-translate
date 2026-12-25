using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

public static partial class KeptEdges
{
    private const int VariationSelector = 0xFE0F;
    private const int ZeroWidthJoiner = 0x200D;
    private const string Punctuation = ",.!?~…";

    public static (string Before, string Words, string After) Split(string text)
    {
        var start = 0;
        for (var next = SkipForward(text, 0); next > start; next = SkipForward(text, start))
        {
            start = next;
        }

        var end = text.Length;
        for (var next = SkipBack(text, start, end); next < end; next = SkipBack(text, start, end))
        {
            end = next;
        }

        return text[start..end].Any(char.IsLetter)
            ? (text[..start], text[start..end], text[end..])
            : (text, "", "");
    }

    public static (string Text, string Emoji) TakeOutEmoji(string text)
    {
        if (!text.EnumerateRunes().Any(IsPictograph))
        {
            return (text, "");
        }

        var words = new StringBuilder();
        var emoji = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
        {
            (IsPictograph(rune) || (emoji.Length > 0 && rune.Value is VariationSelector or ZeroWidthJoiner) ? emoji : words).Append(rune.ToString());
        }

        return (Spaces().Replace(words.ToString(), " ").Trim(), emoji.ToString());
    }

    private static int SkipForward(string text, int start)
    {
        while (start < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(start), out var rune, out var length);
            if (!IsSpaceOrEmoji(rune))
            {
                break;
            }

            start += length;
        }

        var end = start;
        while (end < text.Length && !char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        return IsKept(text[start..end]) ? end : start;
    }

    private static int SkipBack(string text, int start, int end)
    {
        while (end > start)
        {
            Rune.DecodeLastFromUtf16(text.AsSpan(start, end - start), out var rune, out var length);
            if (!IsSpaceOrEmoji(rune))
            {
                break;
            }

            end -= length;
        }

        var wordStart = end;
        while (wordStart > start && !char.IsWhiteSpace(text[wordStart - 1]))
        {
            wordStart--;
        }

        var word = text[wordStart..end];
        return IsKept(word) || Link().IsMatch(word) ? wordStart : end;
    }

    private static bool IsKept(string word)
    {
        if (Smiley().IsMatch(word) || Hashtag().IsMatch(word))
        {
            return true;
        }

        var core = string.Concat(word.EnumerateRunes().Where(r => !IsSpaceOrEmoji(r))).Trim(Punctuation.ToCharArray());
        return core.Length == 0 ? word.EnumerateRunes().Any(IsSpaceOrEmoji) : Laughter().IsMatch(core);
    }

    private static bool IsSpaceOrEmoji(Rune rune) =>
        Rune.IsWhiteSpace(rune)
        || rune.Value is VariationSelector or ZeroWidthJoiner
        || Rune.GetUnicodeCategory(rune) is UnicodeCategory.OtherSymbol or UnicodeCategory.ModifierSymbol;

    private static bool IsPictograph(Rune rune) => rune.Value is >= 0x1F000 and <= 0x1FAFF or >= 0x2600 and <= 0x27BF or >= 0x2B00 and <= 0x2BFF;

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^#[\p{L}\p{N}_]+$")]
    private static partial Regex Hashtag();

    [GeneratedRegex(@"^(?:https?://|www\.)\S+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();

    [GeneratedRegex(@"^(?:[:;=][-'^]?[()\[\]DPpOo*|/\\]+|:3|<3+|[xX][dD]+|\){2,}|\({2,}|\^[_.-]?\^)$", RegexOptions.CultureInvariant)]
    private static partial Regex Smiley();

    [GeneratedRegex(
        @"^(?:(?:b|bw|mw|bu|mu)?(?:h+([aeiou])\1*(?:h+\1+)+h*|([aeiou])\2*h+(?:\2+h+)+\2*)"
        + @"|х+([аеиоі])\3*(?:х+\3+)+х*|([аеиоі])\4*х+(?:\4+х+)+\4*"
        + @"|(?:j+([aeiou])\5*)(?:j+\5+){2,}j*"
        + @"|k{3,}|[ksj]{4,}|(?:rs){2,}|(?:hue){2,}|(?:asd){2,}\w*|[bcdfghjklmnpqrstvwxyzçğş]{6,}"
        + @"|lo+l|lmf?ao|rofl|ptdr|mdr)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Laughter();
}
