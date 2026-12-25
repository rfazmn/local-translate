using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class TextSegmenterTests
{
    private static string[] Sentences(string text) =>
        [.. TextSegmenter.Split(text).Select(s => s.Text).Where(t => t.Length > 0)];

    [Theory]
    [InlineData("One. Two! Three?", new[] { "One.", "Two!", "Three?" })]
    [InlineData("Dr. Smith met Mr. Jones. They talked.", new[] { "Dr. Smith met Mr. Jones.", "They talked." })]
    [InlineData("It costs 2.50 today. OK.", new[] { "It costs 2.50 today.", "OK." })]
    [InlineData("J. R. R. Tolkien wrote it.", new[] { "J. R. R. Tolkien wrote it." })]
    [InlineData("He said \"Stop.\" Then he left.", new[] { "He said \"Stop.\"", "Then he left." })]
    [InlineData("Kitap, kalem vb. İhtiyaçları aldım. Sonra döndüm.", new[] { "Kitap, kalem vb. İhtiyaçları aldım.", "Sonra döndüm." })]
    public void Split_SeveralSentences_ReturnsOneSegmentEach(string text, string[] expected) => Assert.Equal(expected, Sentences(text));

    [Theory]
    [InlineData("de", "Am 3. Oktober ist Feiertag. Alle haben frei.", new[] { "Am 3. Oktober ist Feiertag.", "Alle haben frei." })]
    [InlineData("de", "Er kam z.B. Montag. Sie sagte: „Gut.“ Dann ging er.", new[] { "Er kam z.B. Montag.", "Sie sagte: „Gut.“", "Dann ging er." })]
    [InlineData("tr", "Toplantı 5. Kattadır. Geç kalma.", new[] { "Toplantı 5. Kattadır.", "Geç kalma." })]
    [InlineData("en", "He was 21. Then he left.", new[] { "He was 21.", "Then he left." })]
    [InlineData("es", "Hola. ¿Cómo estás? ¡Qué bien!", new[] { "Hola.", "¿Cómo estás?", "¡Qué bien!" })]
    [InlineData("fr", "Il dit : « Bonjour. » Puis il part. « Au revoir. »", new[] { "Il dit : « Bonjour. » Puis il part.", "« Au revoir. »" })]
    [InlineData("pt", "A Sra. Silva chegou. O Dr. Costa saiu.", new[] { "A Sra. Silva chegou.", "O Dr. Costa saiu." })]
    [InlineData("ru", "Это дом. Он новый.", new[] { "Это дом.", "Он новый." })]
    public void Split_OtherLanguages_FollowsTheirRules(string language, string text, string[] expected) =>
        Assert.Equal(expected, TextSegmenter.Split(text, language).Select(s => s.Text).Where(t => t.Length > 0));

    [Fact]
    public void Split_WrappedLines_JoinsThem() =>
        Assert.Equal(["This sentence was wrapped by a PDF viewer."], Sentences("This sentence was\nwrapped by a PDF\r\nviewer."));

    [Fact]
    public void Split_HyphenatedLineEnd_JoinsTheWord() =>
        Assert.Equal(["The translation works."], Sentences("The transla-\ntion works."));

    [Theory]
    [InlineData("First paragraph.\n\nSecond paragraph.")]
    [InlineData("- item one\n- item two\n\n    indented. Twice.")]
    [InlineData("Title\nBody text.  Double space.")]
    public void Join_SplitText_KeepsLayout(string text) =>
        Assert.Equal(text, TextSegmenter.Join(TextSegmenter.Split(text)));

    [Fact]
    public void Split_VeryLongSentence_KeepsEveryWord()
    {
        var text = string.Join(' ', Enumerable.Range(0, 400).Select(i => $"word{i}"));
        var segments = TextSegmenter.Split(text);
        Assert.All(segments, s => Assert.InRange(s.Text.Length, 1, TextSegmenter.MaxSegmentLength));
        Assert.Equal(text, TextSegmenter.Join(segments));
    }

    [Fact]
    public void Split_LongTextWithoutSpaces_KeepsEveryCharacter()
    {
        var text = new string('x', 1700);
        Assert.Equal(text, TextSegmenter.Join(TextSegmenter.Split(text)));
    }

    [Theory]
    [InlineData("1. Aç\n2. Kapat", "Aç|Kapat")]
    [InlineData("- süt\n• ekmek", "süt|ekmek")]
    [InlineData("a) one\nb) two", "one|two")]
    [InlineData("2. Dünya Savaşı", "2. Dünya Savaşı")]
    [InlineData("-5 derece", "-5 derece")]
    public void Split_ListMarkers_AreNotTranslated(string text, string expected)
    {
        var segments = TextSegmenter.Split(text, "tr", keepLines: true);
        Assert.Equal(expected, string.Join('|', segments.Select(s => s.Text).Where(t => t.Length > 0)));
        Assert.Equal(text, TextSegmenter.Join(segments));
    }
}
