using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using LocalTranslate.Core.Settings;
using Xunit;

namespace LocalTranslate.Tests;

public class ScreenTextReaderTests
{
    private static readonly ScreenImage Image = new(new ScreenRect(0, 0, 1, 1), new byte[4]);

    private static async Task<(ScreenText Result, string Asked)> ReadAsync(params (string Language, string Text)[] results)
    {
        var recognizer = new FakeTextRecognizer(results);
        var settings = new MemorySettings(new AppSettings { HomeLanguage = "tr", OtherLanguage = "en" });
        var result = await new ScreenTextReader(recognizer, settings).ReadAsync(Image, TestContext.Current.CancellationToken);
        return (result, string.Join(',', recognizer.Asked));
    }

    [Fact]
    public async Task ReadAsync_TextInTheOtherLanguage_StopsAtTheFirstMatch()
    {
        var (result, asked) = await ReadAsync(("tr", "The door is open"), ("en", "The door is open"));
        Assert.Equal(new ScreenText(ScreenTextStatus.Success, "The door is open"), result);
        Assert.Equal("en", asked);
    }

    [Fact]
    public async Task ReadAsync_TextInTheHomeLanguage_UsesItsRecognizer()
    {
        var (result, asked) = await ReadAsync(("en", "Bugün hava gok guzel ve iyi"), ("tr", "Bugün hava çok güzel ve iyi"));
        Assert.Equal("Bugün hava çok güzel ve iyi", result.Text);
        Assert.Null(result.Missing);
        Assert.Equal("en,tr", asked);
    }

    [Fact]
    public async Task ReadAsync_RecognizerOfTheLanguageMissing_NamesIt()
    {
        var (result, _) = await ReadAsync(("en", "Bugün hava gok guzel ve iyi"));
        Assert.Equal(ScreenTextStatus.Success, result.Status);
        Assert.Equal("tr", result.Missing?.Code);
    }

    [Fact]
    public async Task ReadAsync_NothingFound_SaysSo() =>
        Assert.Equal(ScreenTextStatus.NoText, (await ReadAsync(("en", ""), ("tr", "  "))).Result.Status);

    [Fact]
    public async Task ReadAsync_NoRecognizer_SaysSo() =>
        Assert.Equal(ScreenTextStatus.NoRecognizer, (await ReadAsync()).Result.Status);
}
