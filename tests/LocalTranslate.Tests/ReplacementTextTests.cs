using LocalTranslate.Core.Selection;
using Xunit;

namespace LocalTranslate.Tests;

public class ReplacementTextTests
{
    [Theory]
    [InlineData("merhaba", "hello", "hello")]
    [InlineData(" merhaba ", "hello", " hello ")]
    [InlineData("\tmerhaba\r\n", " hello\n", "\thello\r\n")]
    [InlineData("a\nb", "c\nd", "c\nd")]
    [InlineData("  ", "x", "  ")]
    public void Compose_AnyText_KeepsTheSpaceAroundIt(string original, string translation, string expected) =>
        Assert.Equal(expected, ReplacementText.Compose(original, translation));

    [Theory]
    [InlineData("one line\r\n", true)]
    [InlineData("one line\n", true)]
    [InlineData("one line", false)]
    [InlineData("two\r\nlines\r\n", false)]
    [InlineData("two\nlines", false)]
    [InlineData("", false)]
    public void LooksLikeCopiedLine_OnlySingleLineWithItsBreak_IsTrue(string text, bool expected) =>
        Assert.Equal(expected, ReplacementText.LooksLikeCopiedLine(text));
}
