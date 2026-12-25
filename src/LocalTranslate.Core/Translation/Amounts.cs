using System.Text.RegularExpressions;

namespace LocalTranslate.Core.Translation;

public static partial class Amounts
{
    private const string Lira = @"TL|(?-i:TRY)|₺|lira\p{L}*|lire|líra\p{L}*|liira\p{L}*|liry?|livres?\sturques?|libras?\sturcas?|лир[аыу]?|лір[аиу]?";
    private const string Euro = @"€|EUR|euro(?!p)\p{L}*|euró\p{L}*|avro\p{L}*|евро(?!п)\p{L}*|євро(?!п)\p{L}*";
    private const string Dollar = @"\$|USD|dollar\p{L}*|dollár\p{L}*|dolar\p{L}*|dólar\p{L}*|доллар\p{L}*|долар\p{L}*";
    private const string Pound = @"£|GBP|pounds?|sterlin\p{L}*|pfund|livres?|libras?|libry|liber|pond|pund|puntaa?|font|фунт\p{L}*";
    private const string Ruble = @"₽|RUB|rou?bl\p{L}*|rubl\p{L}*|rubel\p{L}*|rupla\p{L}*|рубл\p{L}*";
    private const string Names = Lira + "|" + Euro + "|" + Dollar + "|" + Pound + "|" + Ruble;

    public static string Restore(string source, string translation)
    {
        var wanted = Find(source).ToList();
        if (wanted.Count == 0)
        {
            return translation;
        }

        var found = Amount().Matches(translation).ToList();
        wanted.RemoveAll(w => found.Find(m => IsSameNumber(m, w.Number) && MarkerOf(m) is { Length: > 0 } marker && Currency(marker) == Currency(w.Marker)) is { } right
            && found.Remove(right));

        var changes = new List<(Match Match, string Text)>();
        foreach (var (number, marker, isBefore, gap) in wanted)
        {
            if (found.Where(m => IsSameNumber(m, number)).MaxBy(m => MarkerOf(m).Length > 0) is not { } match)
            {
                continue;
            }

            found.Remove(match);
            var isSymbol = marker.Length == 1 || marker.All(char.IsAsciiLetterUpper);
            if (MarkerOf(match).Length > 0 || (isSymbol && !NameAfterNextWord().IsMatch(translation, match.Index + match.Length)))
            {
                var value = match.Groups["number"].Value;
                changes.Add((match, isBefore ? marker + gap + value : value + gap + marker));
            }
        }

        return changes.OrderByDescending(c => c.Match.Index)
            .Aggregate(translation, (text, change) => text[..change.Match.Index] + change.Text + text[(change.Match.Index + change.Match.Length)..]);
    }

    private static IEnumerable<(string Number, string Marker, bool IsBefore, string Gap)> Find(string source)
    {
        foreach (Match match in Amount().Matches(source))
        {
            if (match.Groups["before"].Success)
            {
                yield return (match.Groups["number"].Value, match.Groups["before"].Value, true, match.Groups["gapBefore"].Value);
            }
            else if (match.Groups["after"].Success)
            {
                yield return (match.Groups["number"].Value, match.Groups["after"].Value, false, match.Groups["gapAfter"].Value);
            }
        }
    }

    private static string MarkerOf(Match match) => match.Groups["before"].Success ? match.Groups["before"].Value : match.Groups["after"].Value;

    private static bool IsSameNumber(Match match, string number) => ValueOf(match.Groups["number"].Value) == ValueOf(number);

    private static string ValueOf(string number) => GroupMark().Replace(number, "").Replace(',', '.');

    private static string Currency(string marker) => Known().Match(marker).Groups.Values.Skip(1).First(g => g.Success).Name;

    [GeneratedRegex(@"[.,](?=\d{3}(?!\d))")]
    private static partial Regex GroupMark();

    [GeneratedRegex("^(?:(?<TRY>" + Lira + ")|(?<EUR>" + Euro + ")|(?<USD>" + Dollar + ")|(?<GBP>" + Pound + ")|(?<RUB>" + Ruble + "))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Known();

    [GeneratedRegex(@"\G\s?\p{L}+[\s-](?:" + Names + @")(?!\p{L})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameAfterNextWord();

    [GeneratedRegex(@"(?:(?<before>[₺€$£₽])(?<gapBefore>\s?))?(?<![\d.,])(?<number>\d+(?:[.,]\d+)*)(?:(?<gapAfter>\s?)(?<after>" + Names + @")(?!\p{L}))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Amount();
}
