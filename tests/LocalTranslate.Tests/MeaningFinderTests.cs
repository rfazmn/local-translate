using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class MeaningFinderTests
{
    private static readonly LanguagePair Pair = new("tr", "en");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static MeaningFinder.Alternatives Answers(params (string Text, RankedText[] Results)[] answers) =>
        (text, count, _) => Task.FromResult<IReadOnlyList<RankedText>>(
            [.. answers.Where(a => a.Text == text).SelectMany(a => a.Results).Take(count)]);

    [Fact]
    public async Task FindAsync_WordWithSeveralMeanings_OrdersAndConfirmsThem()
    {
        var forward = Answers(
            ("yüz", [new("Face.", 0.5f), new("a hundred", 0.3f), new("Yüz", 0.3f), new("Let's go!", 0.2f), new("swim", 0.1f), new("faces", 0.1f), new("Türkiye", 0.09f)]),
            ("bir yüz", [new("a face", 0.6f)]));
        var backward = Answers(
            ("face", [new("Yüz.", 0.6f), new("surat", 0.2f), new("yüze", 0.1f)]),
            ("hundred", [new("yüz", 0.9f)]),
            ("swim", [new("yüzmek", 0.7f), new("yüz", 0.2f)]),
            ("türkiye", [new("Türkiye", 0.9f)]));

        var meanings = await new MeaningFinder(Pair, forward, backward).FindAsync(" yüz ", Token);

        Assert.Equal(["face", "hundred", "swim"], meanings.Select(m => m.Text));
        Assert.Equal(["yüz", "surat"], meanings[0].SameAs);
        Assert.Equal([3, 2, 1], meanings.Select(m => m.Strength));
    }

    [Fact]
    public async Task FindAsync_NoReverseModel_ShowsAnswersUnconfirmed()
    {
        var meanings = await new MeaningFinder(Pair, Answers(("kitap", [new("book", 0.9f)])), null).FindAsync("kitap", Token);
        Assert.Equal("book", Assert.Single(meanings).Text);
        Assert.Empty(meanings[0].SameAs);
    }

    [Fact]
    public async Task FindAsync_CapitalizedWord_KeepsTheCapital()
    {
        var forward = Answers(("almanya", [new("germany", 0.6f)]), ("Almanya", [new("Germany", 0.9f), new("aGermany", 0.2f)]));
        var meanings = await new MeaningFinder(Pair, forward, null).FindAsync("Almanya", Token);
        Assert.Equal(["Germany"], meanings.Select(m => m.Text));
    }

    [Theory]
    [InlineData("yüz", true)]
    [InlineData("geçmiş olsun", true)]
    [InlineData("don't", true)]
    [InlineData("a", false)]
    [InlineData("", false)]
    [InlineData("123", false)]
    [InlineData("Nasılsın?", false)]
    [InlineData("haha", false)]
    [InlineData("bugün hava çok güzel", true)]
    [InlineData("bugün hava çok güzel dedi", false)]
    [InlineData("a@b.com", false)]
    public void CanLookUp_Text_AcceptsOnlyShortPhrases(string text, bool expected) =>
        Assert.Equal(expected, MeaningFinder.CanLookUp(text));
}
