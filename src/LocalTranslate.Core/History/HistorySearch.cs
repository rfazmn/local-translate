using System.Globalization;

namespace LocalTranslate.Core.History;

public static class HistorySearch
{
    private const CompareOptions Loosely = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private static readonly CompareInfo[] Alphabets = [CultureInfo.InvariantCulture.CompareInfo, CultureInfo.GetCultureInfo("tr").CompareInfo];

    public static IEnumerable<HistoryEntry> Find(IEnumerable<HistoryEntry> entries, string query)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return entries.Where(e => words.All(w => Contains(e.Text, w) || Contains(e.Translation, w)));
    }

    private static bool Contains(string text, string word) => Alphabets.Any(a => a.IndexOf(text, word, Loosely) >= 0);
}
