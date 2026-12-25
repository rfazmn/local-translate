using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class ChatWordsTests
{
    [Theory]
    [InlineData("idk what to do", "en", "I don't know what to do")]
    [InlineData("where r u?", "en", "where are you?")]
    [InlineData("sooooo goooood", "en", "so good")]
    [InlineData("helloooo", "en", "hello")]
    [InlineData("noooo", "en", "no")]
    [InlineData("çoook güzel", "tr", "çok güzel")]
    [InlineData("slm nbr", "tr", "selam naber")]
    [InlineData("bi dk, geliyom", "tr", "bir dakika, geliyorum")]
    [InlineData("the UR standard", "en", "the UR standard")]
    [InlineData("see www.im.com/rn or @rn or im@rn.com", "en", "see www.im.com/rn or @rn or im@rn.com")]
    [InlineData("aaa batteries", "en", "aaa batteries")]
    [InlineData("don't", "en", "don't")]
    [InlineData("im Haus", "de", "im Haus")]
    public void Expand_ChatText_WritesWordsInFull(string text, string language, string expected) =>
        Assert.Equal(expected, ChatWords.Expand(text, language));
}
