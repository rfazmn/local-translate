using LocalTranslate.Core.Selection;
using Xunit;

namespace LocalTranslate.Tests;

public class PopupPlacementTests
{
    private static readonly ScreenRect Screen = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(100, 100, 200, 20, 100, 128)]
    [InlineData(100, 950, 200, 20, 100, 742)]
    [InlineData(1800, 100, 50, 20, 1520, 128)]
    [InlineData(0, 0, 1920, 1040, 0, 840)]
    public void Place_AnyAnchor_StaysVisible(int x, int y, int width, int height, int expectedX, int expectedY) =>
        Assert.Equal((expectedX, expectedY), PopupPlacement.Place(new ScreenRect(x, y, width, height), 400, 200, Screen));

    [Fact]
    public void Place_MonitorHasNegativeCoordinates_StaysOnIt() =>
        Assert.Equal((-1900, 58), PopupPlacement.Place(new ScreenRect(-1900, 30, 10, 20), 400, 200, new ScreenRect(-1920, 0, 1920, 1040)));
}
