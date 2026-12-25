using System.Globalization;
using System.Text.Json;
using LocalTranslate.Core.Languages;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class EverydayTextTests(InstalledModelsFixture models, ITestOutputHelper output) : IClassFixture<InstalledModelsFixture>
{
    private static readonly EverydayText[] Texts = JsonSerializer.Deserialize<EverydayText[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "everyday-texts.json")), JsonSerializerOptions.Web)!;

    public static TheoryData<string> TextsIn(string language) => [.. Texts.Where(t => t.Source == language).Select(t => t.Text)];

    [Theory]
    [MemberData(nameof(TextsIn), "en")]
    public Task TranslateAsync_EnglishText_KeepsWhatMatters(string text) => CheckAsync("en", text);

    [Theory]
    [MemberData(nameof(TextsIn), "tr")]
    public Task TranslateAsync_TurkishText_KeepsWhatMatters(string text) => CheckAsync("tr", text);

    private async Task CheckAsync(string language, string text)
    {
        var item = Texts.Single(t => t.Source == language && t.Text == text);
        var pair = new LanguagePair(item.Source, item.Target);
        Assert.SkipWhen(models.Store.Find(pair) is null, $"The {pair} model is not installed.");

        var result = await models.Translator.TranslateAsync(text, pair, keepLines: true, TestContext.Current.CancellationToken);
        output.WriteLine($"{pair}: {text.ReplaceLineEndings(" / ")}  =>  {result.Text.ReplaceLineEndings(" / ")}");
        Assert.Empty(Problems(item, result.Text));
    }

    private static IEnumerable<string> Problems(EverydayText item, string result)
    {
        var context = $" in \"{result}\"";
        foreach (var part in (item.Keep ?? []).Where(p => !result.Contains(p, StringComparison.Ordinal)))
        {
            yield return $"lost \"{part}\"{context}";
        }

        var culture = CultureInfo.GetCultureInfo(item.Target);
        if (item.AnyOf is { } words && !words.Any(w => result.ToLower(culture).Contains(w.ToLower(culture), StringComparison.Ordinal)))
        {
            yield return $"none of {string.Join(", ", words)}{context}";
        }

        if (item.Text.Count(c => c == '\n') != result.Count(c => c == '\n'))
        {
            yield return "lines changed" + context;
        }

        if (char.IsLetter(item.Text[^1]) && result.EndsWith('.'))
        {
            yield return "added a period" + context;
        }

        if (result.StartsWith("- ", StringComparison.Ordinal) && !item.Text.StartsWith('-'))
        {
            yield return "added a dash" + context;
        }

        var tokens = result.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length > 4 * item.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length + 4 || tokens.Any(t => t.Length > item.Text.Length + 25))
        {
            yield return "far too long" + context;
        }
    }
}
