using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class KeptEdgesTests
{
    [Theory]
    [InlineData("hahaha what a joke", "hahaha ", "what a joke", "")]
    [InlineData("Hahaha, ne şaka!", "Hahaha, ", "ne şaka!", "")]
    [InlineData("çok komiksin hahaha", "", "çok komiksin", " hahaha")]
    [InlineData("lol 😂 stop it xD", "lol 😂 ", "stop it", " xD")]
    [InlineData("görüşürüz😊", "", "görüşürüz", "😊")]
    [InlineData("❤️ 👍🏽 merhaba 👨‍👩‍👧", "❤️ 👍🏽 ", "merhaba", " 👨‍👩‍👧")]
    [InlineData("Teşekkürler ❤️!", "", "Teşekkürler", " ❤️!")]
    [InlineData("tamam :)", "", "tamam", " :)")]
    [InlineData("Ça va ?", "", "Ça va ?", "")]
    [InlineData("see point 8)", "", "see point 8)", "")]
    [InlineData("windows xp", "", "windows xp", "")]
    [InlineData("hahaha", "hahaha", "", "")]
    [InlineData("😊", "😊", "", "")]
    [InlineData("hahaha 123", "hahaha 123", "", "")]
    [InlineData("", "", "", "")]
    [InlineData("#oyun çok güzel #gaming", "#oyun ", "çok güzel", " #gaming")]
    [InlineData("look https://example.com/a?b=1", "", "look", " https://example.com/a?b=1")]
    [InlineData("https://example.com adresine bak", "", "https://example.com adresine bak", "")]
    public void Split_AnyText_SeparatesLaughterAndEmojiFromWords(string text, string before, string words, string after) =>
        Assert.Equal((before, words, after), KeptEdges.Split(text));

    [Fact]
    public void Split_HalfAnEmoji_KeepsIt()
    {
        Assert.Equal(("\uDE00", "merhaba", "\uD83D"), KeptEdges.Split("\uDE00merhaba\uD83D"));
        Assert.False(MeaningFinder.CanLookUp("\uDE00merhaba"));
    }

    [Theory]
    [InlineData("i love ❤️ this game", "i love this game", "❤️")]
    [InlineData("geldim 👍🏽 sen 🚗 neredesin", "geldim sen neredesin", "👍🏽🚗")]
    [InlineData("hava 25 °C oldu", "hava 25 °C oldu", "")]
    public void TakeOutEmoji_EmojiInsideSentence_IsSeparated(string text, string words, string emoji) =>
        Assert.Equal((words, emoji), KeptEdges.TakeOutEmoji(text));

    [Theory]
    [InlineData("haha")]
    [InlineData("HAHAHAHAHA")]
    [InlineData("ahahah")]
    [InlineData("haahahaa")]
    [InlineData("bwahaha")]
    [InlineData("hehe")]
    [InlineData("jajaja")]
    [InlineData("ахахах")]
    [InlineData("хаха")]
    [InlineData("kkkk")]
    [InlineData("sjsjsj")]
    [InlineData("asdasdasd")]
    [InlineData("skdjfhskdf")]
    [InlineData("lmao")]
    public void Split_Laughter_IsKept(string laughter) =>
        Assert.Equal((laughter + " ", "word", ""), KeptEdges.Split(laughter + " word"));

    [Theory]
    [InlineData("hija")]
    [InlineData("Jojo")]
    [InlineData("aha")]
    [InlineData("hehehedef")]
    [InlineData("hahn")]
    [InlineData("papa")]
    [InlineData("jaja")]
    [InlineData("straight")]
    public void Split_OrdinaryWord_IsTranslated(string word) =>
        Assert.Equal(("", word + " word", ""), KeptEdges.Split(word + " word"));
}
