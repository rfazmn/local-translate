using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using Xunit;

namespace LocalTranslate.Tests;

public class ScreenImageTests
{
    private static ScreenImage Create(ScreenRect area) => new(area, [.. Enumerable.Range(0, area.Width * area.Height).SelectMany(i => Enumerable.Repeat((byte)i, 4))]);

    [Fact]
    public void Crop_ScreenAtNegativePosition_TakesTheRightPixels()
    {
        var part = Create(new ScreenRect(-2, 0, 4, 3)).Crop(new ScreenRect(-1, 1, 2, 2));
        Assert.Equal(new ScreenRect(-1, 1, 2, 2), part.Area);
        Assert.Equal([5, 6, 9, 10], part.Pixels.Where((_, i) => i % 4 == 0));
    }

    [Fact]
    public void Crop_BoxOutsideTheScreen_IsCutOff() =>
        Assert.Equal(new ScreenRect(1, 2, 3, 1), Create(new ScreenRect(0, 0, 4, 3)).Crop(new ScreenRect(1, 2, 10, 10)).Area);

    [Fact]
    public void Resize_TwiceTheSize_FillsInBetween()
    {
        var image = Create(new ScreenRect(0, 0, 2, 1)).Resize(2);
        Assert.Equal((4, 2), (image.Width, image.Height));
        Assert.Equal([0, 0, 1, 1], image.Pixels.Where((_, i) => i % 4 == 0).Take(4));
    }

    [Fact]
    public void Resize_Edge_StaysSharpAndInRange()
    {
        byte[] row = [0, 0, 255, 255];
        var image = new ScreenImage(new ScreenRect(0, 0, 4, 1), [.. row.SelectMany(v => Enumerable.Repeat(v, 4))]).Resize(2);
        Assert.Equal([0, 0, 0, 52, 203, 255, 255, 255], image.Pixels.Where((_, i) => i % 4 == 0).Take(8));
    }

    [Fact]
    public void Constructor_WrongNumberOfPixels_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenImage(new ScreenRect(0, 0, 2, 2), new byte[4]));
}
