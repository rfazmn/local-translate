using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Words;
using Xunit;

namespace LocalTranslate.Tests;

public class WordRulesTests
{
    private static readonly WordEntry[] Entries =
    [
        new("en", "what a joke", "tr", "ne şaka"),
        new("tr", "Çınar Kafe", "en", "Plane Tree Cafe"),
        new("en", "flag", "tr", "bayrak"),
        new("en", "iPhone", "tr", "iPhone"),
    ];

    private static readonly LanguagePair ToTurkish = new("en", "tr");
    private static readonly LanguagePair ToEnglish = new("tr", "en");

    [Theory]
    [InlineData("what a joke", "ne şaka")]
    [InlineData("What a joke!!", "Ne şaka!!")]
    [InlineData("plane tree cafe", "Çınar Kafe")]
    [InlineData("a joke", null)]
    [InlineData("...", null)]
    public void FindWhole_Text_UsesTheEntry(string text, string? expected) =>
        Assert.Equal(expected, WordRules.For(Entries, ToTurkish).FindWhole(text));

    [Fact]
    public void FindWhole_OtherDirection_UsesTheEntryBackwards() =>
        Assert.Equal("what a joke", WordRules.For(Entries, ToEnglish).FindWhole("ne şaka"));

    private static async Task<(string Result, string Asked)> TranslateAsync(string sentence, LanguagePair pair, params string[] answers)
    {
        var asked = new List<string>();
        var result = await WordRules.For(Entries, pair).TranslateAsync(sentence, text =>
        {
            asked.Add(text);
            return Task.FromResult(answers[asked.Count - 1]);
        });
        return (result, string.Join('|', asked));
    }

    [Theory]
    [InlineData("Take the flag.", "Bayrağı al.")]
    [InlineData("Take the flags.", "Sancakları al.")]
    [InlineData("Nothing to change.", "Değişecek bir şey yok.")]
    public async Task TranslateAsync_WordAlreadyRightOrNotThere_AsksOnce(string sentence, string answer) =>
        Assert.Equal((answer, sentence), await TranslateAsync(sentence, ToTurkish, answer));

    [Fact]
    public async Task TranslateAsync_OtherWordChosen_PutsTheWantedWordIn() => Assert.Equal(
        ("Bayrağı al.", "Take the flag.|Take the bayrak."),
        await TranslateAsync("Take the flag.", ToTurkish, "Sancağı al.", "Bayrağı al."));

    [Fact]
    public async Task TranslateAsync_WantedWordLost_UsesAStandIn() => Assert.Equal(
        ("I'm at Plane Tree Cafe's door.", "Çınar Kafe'nin kapısındayım.|Plane Tree Cafe'nin kapısındayım.|Zorvex'nin kapısındayım."),
        await TranslateAsync("Çınar Kafe'nin kapısındayım.", ToEnglish, "I'm at the sycamore.", "I'm at the plane.", "I'm at Zorvex's door."));

    [Fact]
    public async Task TranslateAsync_TwoWordsLost_KeepsThemApart()
    {
        WordEntry[] entries = [new("en", "raid", "tr", "baskın"), new("en", "guild", "tr", "lonca")];
        var answers = new Queue<string>(["Kulüp akını bugün", "Kulüp akını bugün", "Zorvex Zorvexb bugün"]);
        var result = await WordRules.For(entries, ToTurkish).TranslateAsync("The guild raid is today", _ => Task.FromResult(answers.Dequeue()));
        Assert.Equal("lonca baskın bugün", result);
    }

    [Fact]
    public async Task TranslateAsync_NothingHelps_KeepsThePlainTranslation() =>
        Assert.Equal("Sancağı al.", (await TranslateAsync("Take the flag.", ToTurkish, "Sancağı al.", "Süngüsünü al.", "Onu al.")).Result);

    [Fact]
    public void FixCapitals_NameInSentence_IsWrittenAsInTheEntry() =>
        Assert.Equal("yeni iPhone aldım", WordRules.For(Entries, ToTurkish).FixCapitals("yeni iphone aldım"));
}
