using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class WritingStyleTests
{
    [Theory]
    [InlineData("what a joke", "en", "What a joke")]
    [InlineData("iyi denemeydi", "tr", "İyi denemeydi")]
    [InlineData("ışığı kapat", "tr", "Işığı kapat")]
    [InlineData("apple", "en", "apple")]
    [InlineData("Already fine", "en", "Already fine")]
    [InlineData("he lives in Germany", "en", "he lives in Germany")]
    [InlineData("what I said", "en", "What I said")]
    [InlineData("NO WAY!!!", "en", "No way!!!")]
    [InlineData("IŞIKLARI KAPAT", "tr", "Işıkları kapat")]
    [InlineData("STOP", "en", "STOP")]
    [InlineData("NATO", "en", "NATO")]
    public void Prepare_LowercaseSentence_StartsWithACapital(string source, string language, string expected) =>
        Assert.Equal(expected, WritingStyle.Prepare(source, language));

    [Theory]
    [InlineData("ne şaka", "What a joke.", "en", "what a joke")]
    [InlineData("ne şaka.", "What a joke.", "en", "what a joke.")]
    [InlineData("Ne şaka", "What a joke.", "en", "What a joke")]
    [InlineData("nasıl yaptın", "How did you do that?", "en", "how did you do that?")]
    [InlineData("yarın görüşürüz", "I'll see you tomorrow.", "en", "I'll see you tomorrow")]
    [InlineData("nice try", "İyi denemeydi.", "tr", "iyi denemeydi")]
    [InlineData("lights off", "Işıkları kapat.", "tr", "ışıkları kapat")]
    [InlineData("he lives in Germany", "Almanya'da yaşıyor.", "tr", "Almanya'da yaşıyor")]
    [InlineData("i dont get it", "- Anlamıyorum.", "tr", "anlamıyorum")]
    [InlineData("wait", "Bekle...", "tr", "bekle...")]
    [InlineData("nine am", "Saat 9 a.m.", "en", "saat 9 a.m.")]
    [InlineData("anything", "", "en", "")]
    [InlineData("that movie was boring", "O film sıkıcıydı.", "tr", "o film sıkıcıydı")]
    [InlineData("geldim", "I came.", "en", "I came")]
    [InlineData("STOP IT", "Durdur şunu.", "tr", "DURDUR ŞUNU")]
    [InlineData("LIGHTS OFF!!", "Işıkları kapat!", "tr", "IŞIKLARI KAPAT!!")]
    [InlineData("hadi ama!!!", "Come on!!!!!!", "en", "come on!!!")]
    [InlineData("fiyatı 25,99", "The price is 25.99.", "en", "the price is 25.99")]
    [InlineData("discord aç", "Discord open.", "tr", "discord open")]
    [InlineData("işim var", "I'm busy. I can't.", "en", "I'm busy. I can't")]
    public void Apply_Translation_FollowsTheSource(string source, string translation, string language, string expected) =>
        Assert.Equal(expected, WritingStyle.Apply(source, translation, language));

    [Theory]
    [InlineData("I can't believe it", "Buna inanamıyorum.", "buna inanamıyorum")]
    [InlineData("What a joke", "Ne şaka ama.", "Ne şaka ama")]
    public void Apply_AfterLaughter_FollowsTheWords(string source, string translation, string expected) =>
        Assert.Equal(expected, WritingStyle.Apply(source, translation, "tr", followsLaughter: true));
}
