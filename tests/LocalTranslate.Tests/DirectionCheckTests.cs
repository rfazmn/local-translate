using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class DirectionCheckTests
{
    private readonly FakeEngineFactory _engines = new();

    private async Task<LanguagePair> ResolveAsync(string text)
    {
        _engines.Alternatives = (pair, word) => (pair.Source, word) switch
        {
            ("en", "masa") => [new("Maza.", 0.6f), new("masa", 0.3f)],
            ("tr", "masa") => [new("table", 0.8f)],
            ("en", "pen") => [new("kalem", 0.8f)],
            ("tr", "pen") => [new("pen", 0.8f)],
            _ => [new("taksi", 0.5f)],
        };
        using var service = new TranslationService(
            new FakeModels(Fake.Model("tr", "en"), Fake.Model("en", "tr")), new MemorySettings(new() { HomeLanguage = "tr", OtherLanguage = "en" }),
            [_engines], Microsoft.Extensions.Logging.Abstractions.NullLogger<TranslationService>.Instance);
        return await service.ResolvePairAsync(text, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("masa", "tr")]
    [InlineData("pen", "en")]
    [InlineData("taksi", "en")]
    public async Task ResolvePairAsync_UnclearWord_AvoidsTheDirectionThatCopiesIt(string text, string source) =>
        Assert.Equal(source, (await ResolveAsync(text)).Source);

    [Fact]
    public async Task ResolvePairAsync_KnownLanguage_LoadsNothing()
    {
        Assert.Equal("tr", (await ResolveAsync("güneş")).Source);
        Assert.Equal(0, _engines.Created);
    }
}
