using LocalTranslate.Core.Screen;
using Xunit;

namespace LocalTranslate.Tests;

public class TextLayoutTests
{
    private const double Letter = 10;
    private const double Line = 16;

    private static TextLine Row(string text, double top, double left = 0, double height = Line) => new(text, left, top, text.Length * Letter, height);

    [Fact]
    public void Join_WrappedSentence_BecomesOneLine() => Assert.Equal(
        "The quick brown fox jumps over the lazy dog and sleeps. Then",
        TextLayout.Join([Row("The quick brown fox jumps", 0), Row("over the lazy dog and", 20), Row("sleeps. Then", 40)]));

    [Fact]
    public void Join_MenuItems_StaySeparate() => Assert.Equal(
        "New Game\nLoad Game\nSettings\nQuit to Desktop",
        TextLayout.Join([Row("New Game", 0), Row("Load Game", 20), Row("Settings", 40), Row("Quit to Desktop", 60)]));

    [Fact]
    public void Join_LineWithRoomForTheNextWord_EndsThere() => Assert.Equal(
        "milk\nbread and butter from the shop",
        TextLayout.Join([Row("milk", 0), Row("bread and butter from the", 20), Row("shop", 40)]));

    [Fact]
    public void Join_LargeGapOrOtherSize_StartsAParagraph() => Assert.Equal(
        "Chapter One\n\nit was a cold day\n\nthe end",
        TextLayout.Join([Row("Chapter One", 0, height: 30), Row("it was a cold day", 36), Row("the end", 90)]));

    [Fact]
    public void Join_PartsOfOneRow_AreJoined() => Assert.Equal("Score: 1200", TextLayout.Join([Row("Score:", 0), Row("1200", 1, left: 75)]));

    [Fact]
    public void Join_NoText_IsEmpty() => Assert.Equal("", TextLayout.Join([Row(" ", 0)]));
}
