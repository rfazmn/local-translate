using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Selection;
using Xunit;

namespace LocalTranslate.Tests;

public class ReplacementHistoryTests
{
    private static readonly LanguagePair Pair = new("en", "tr");
    private readonly ReplacementHistory _history = new();

    [Fact]
    public void Find_ReplacedText_ReturnsTheOriginal()
    {
        _history.Add("hahaha what\r\na joke", "hahaha ne\r\nşaka ", Pair);
        Assert.Equal(("hahaha what\r\na joke", Pair), _history.Find("hahaha ne\nşaka"));
        Assert.Null(_history.Find("hahaha ne şaka"));
    }

    [Fact]
    public void Add_SameReplacementTwice_ReturnsTheNewestOriginal()
    {
        _history.Add("fine", "tamam", Pair);
        _history.Add("okay", "tamam", Pair);
        Assert.Equal("okay", _history.Find("tamam")?.Original);
    }

    [Fact]
    public void Add_MoreThanTheLimit_ForgetsTheOldest()
    {
        for (var i = 0; i <= ReplacementHistory.MaxEntries; i++)
        {
            _history.Add($"original {i}", $"text {i}", Pair);
        }

        Assert.Null(_history.Find("text 0"));
        Assert.NotNull(_history.Find("text 1"));
    }

    [Fact]
    public void Clear_RemovesEverything()
    {
        _history.Add("okay", "tamam", Pair);
        _history.Clear();
        Assert.Null(_history.Find("tamam"));
    }
}
