using LocalTranslate.Core.Languages;
using Xunit;

namespace LocalTranslate.Tests;

public class InstalledMeaningTests(InstalledModelsFixture models, ITestOutputHelper output) : IClassFixture<InstalledModelsFixture>
{
    [Theory]
    [InlineData("tr", "en", "yüz", "face", "hundred", "swim")]
    [InlineData("tr", "en", "dolu", "full", "hail")]
    [InlineData("tr", "en", "kara", "land", "black")]
    [InlineData("tr", "en", "saat", "hour", "watch", "clock")]
    [InlineData("tr", "en", "Almanya", "Germany")]
    [InlineData("en", "tr", "spring", "bahar", "yay")]
    [InlineData("en", "tr", "joke", "şaka", "fıkra", "espri")]
    [InlineData("en", "tr", "light", "ışık", "hafif")]
    [InlineData("en", "tr", "match", "maç", "kibrit")]
    [InlineData("en", "tr", "run", "koşmak", "kaçmak")]
    public async Task FindMeaningsAsync_AmbiguousWord_ListsItsMeanings(string source, string target, string word, params string[] expected)
    {
        var pair = new LanguagePair(source, target);
        Assert.SkipUnless(models.Store.Find(pair) is not null && models.Store.Find(new LanguagePair(target, source)) is not null, "Both models are needed.");
        var meanings = await models.Translator.FindMeaningsAsync(word, pair, TestContext.Current.CancellationToken);
        output.WriteLine($"{word}: {string.Join(", ", meanings.Select(m => m.Text))}");
        Assert.All(expected, e => Assert.Contains(e, meanings.Select(m => m.Text)));
        Assert.All(meanings, m => Assert.NotEmpty(m.SameAs));
    }

    [Theory]
    [InlineData("tr", 3, "dolu masa kitap kalem araba elma bardak deniz kapak telefon okul para masal kedi hava saat kara oda sabah anne yemek adam kolay mutlu sokak bilet tatil sinema")]
    [InlineData("en", 3, "table door apple water book pen car glass sea phone school friend money cat weather hour room morning mother food man easy happy street ticket holiday cinema bank park sport")]
    public async Task ResolvePairAsync_SingleWords_FindsTheirLanguage(string language, int allowed, string words)
    {
        Assert.SkipUnless(models.Store.Find(new LanguagePair("en", "tr")) is not null && models.Store.Find(new LanguagePair("tr", "en")) is not null, "Both models are needed.");
        var wrong = new List<string>();
        foreach (var word in words.Split(' '))
        {
            if ((await models.Translator.ResolvePairAsync(word, TestContext.Current.CancellationToken)).Source != language)
            {
                wrong.Add(word);
            }
        }

        output.WriteLine($"wrong: {string.Join(", ", wrong)}");
        Assert.True(wrong.Count <= allowed, $"wrong: {string.Join(", ", wrong)}");
    }
}
