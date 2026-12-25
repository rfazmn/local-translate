using LocalTranslate.Core.Languages;
using Xunit;

namespace LocalTranslate.Tests;

public class LanguageDetectorTests
{
    [Theory]
    [InlineData("kanka neredesin")]
    [InlineData("kanka okulda mısın")]
    [InlineData("hoca bugün gelmedi")]
    [InlineData("hadi maç var")]
    public void Detect_ShortTurkishChat_IsNotAnotherLanguage(string text) => Assert.Equal("tr", LanguageDetector.Detect(text, ["tr", "en"]));

    [Theory]
    [InlineData("The weather is nice today.", "en")]
    [InlineData("How do I install this?", "en")]
    [InlineData("Translation running locally", "en")]
    [InlineData("I visited Beyoğlu and Kadıköy with my friends when we were in the city", "en")]
    [InlineData("Bugün hava çok güzel.", "tr")]
    [InlineData("Bu program nasıl kurulur?", "tr")]
    [InlineData("MERHABA DÜNYA", "tr")]
    [InlineData("İSTANBUL'DA YAŞIYORUM", "tr")]
    [InlineData("Arkadaslar yarin geliyor mu", "tr")]
    [InlineData("Windows için yeni bir uygulama", "tr")]
    public void Detect_KnownLanguage_ReturnsItsCode(string text, string expected) => Assert.Equal(expected, LanguageDetector.Detect(text, ["en", "tr"]));

    [Theory]
    [InlineData("12345 !!!")]
    [InlineData("")]
    public void Detect_NoEvidence_ReturnsNull(string text) => Assert.Null(LanguageDetector.Detect(text, ["en", "tr"]));

    [Theory]
    [InlineData("Guten Morgen, wie geht es dir heute?", "de")]
    [InlineData("Das Wetter ist heute sehr schön.", "de")]
    [InlineData("Bonjour, comment allez-vous aujourd’hui ?", "fr")]
    [InlineData("Il fait très beau et nous allons à la plage.", "fr")]
    [InlineData("Mañana vamos a la playa con los niños.", "es")]
    [InlineData("¿Dónde está la estación de tren?", "es")]
    [InlineData("Domani andiamo al mare con gli amici.", "it")]
    [InlineData("Non so dove sia la stazione.", "it")]
    [InlineData("Amanhã vamos à praia com as crianças.", "pt")]
    [InlineData("Não sei onde fica a estação.", "pt")]
    [InlineData("Morgen gaan we met de kinderen naar het strand.", "nl")]
    [InlineData("Ik weet niet waar het station is.", "nl")]
    [InlineData("Завтра мы поедем на море.", "ru")]
    [InlineData("Завтра ми поїдемо на море.", "uk")]
    [InlineData("Imorgon åker vi till stranden med barnen.", "sv")]
    [InlineData("Jag vet inte var stationen är.", "sv")]
    [InlineData("I morgen tager vi til stranden med børnene.", "da")]
    [InlineData("Jeg ved ikke, hvor stationen er.", "da")]
    [InlineData("Huomenna menemme rannalle lasten kanssa.", "fi")]
    [InlineData("En tiedä missä asema on.", "fi")]
    [InlineData("Zítra pojedeme s dětmi na pláž.", "cs")]
    [InlineData("Nevím, kde je nádraží.", "cs")]
    [InlineData("Holnap a gyerekekkel a strandra megyünk.", "hu")]
    [InlineData("Nem tudom, hol van az állomás.", "hu")]
    [InlineData("Besok kami pergi ke pantai bersama anak-anak.", "id")]
    [InlineData("Saya tidak tahu di mana stasiunnya.", "id")]
    public void Detect_LanguageOutsideTheSettings_IsRecognized(string text, string expected)
    {
        Assert.Equal(expected, LanguageDetector.Detect(text, ["en", "tr"]));
        Assert.Equal(expected, LanguageDetector.Detect(text, [expected, "en"]));
    }

    [Theory]
    [InlineData("The restaurant Chez Marie in Paris", "en")]
    [InlineData("Berlin and München are cities", "en")]
    [InlineData("Paris'te bir restoran", "tr")]
    public void Detect_ForeignNames_KeepsTheExpectedLanguage(string text, string expected) =>
        Assert.Equal(expected, LanguageDetector.Detect(text, ["en", "tr"]));

    [Fact]
    public void Detect_SampleSentences_AreRecognizedNextToAnyLanguage() =>
        Assert.All(Language.All, sample => Assert.All(Language.All, other =>
            Assert.Equal(sample.Code, LanguageDetector.Detect(sample.Sample, [sample.Code, other.Code]))));

    [Theory]
    [InlineData("tr", "tr")]
    [InlineData("tur", "tr")]
    [InlineData("DEU", "de")]
    [InlineData("pt_BR", "pt")]
    [InlineData("es-MX", "es")]
    [InlineData("ja", null)]
    [InlineData("ROMANCE", null)]
    [InlineData("", null)]
    public void Find_AnyCode_ReturnsTheSupportedLanguage(string code, string? expected) => Assert.Equal(expected, Language.Find(code)?.Code);

    [Fact]
    public void SupportedLanguages_MatchTheLanguageList() =>
        Assert.Equal(Language.All.Select(l => l.Code).Order(), LanguageDetector.SupportedLanguages.Order());
}
