using LocalTranslate.Core.Selection;
using Xunit;

namespace LocalTranslate.Tests;

public class ContextMenuPlacementTests
{
    private const int Width = 90;
    private const int Height = 32;
    private static readonly ScreenRect Screen = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(500, 300, true)]
    [InlineData(524, 312, true)]
    [InlineData(700, 600, true)]
    [InlineData(499, 293, true)]
    [InlineData(500, 280, false)]
    [InlineData(600, 450, false)]
    [InlineData(600, 300, false)]
    [InlineData(490, 400, false)]
    public void IsOpenedAt_PointerPosition_AcceptsOnlyCorners(int x, int y, bool expected) =>
        Assert.Equal(expected, ContextMenuPlacement.IsOpenedAt(new ScreenRect(500, 300, 200, 300), x, y));

    [Theory]
    [InlineData(500, 300, 500, 300, 500, 264)]
    [InlineData(500, 700, 500, 1000, 500, 1004)]
    [InlineData(500, 10, 500, 10, 500, 314)]
    [InlineData(1720, 300, 1920, 300, 1830, 264)]
    public void PlaceButton_RoomNearPointer_IsNextToMenu(int menuX, int menuY, int pointerX, int pointerY, int expectedX, int expectedY) =>
        Assert.Equal((expectedX, expectedY), Place(new ScreenRect(menuX, menuY, 200, 300), pointerX, pointerY));

    [Theory]
    [InlineData(0, 0, 200, 1040, 0, 0)]
    [InlineData(1720, 0, 200, 1040, 1720, 0)]
    [InlineData(1000, 20, 200, 1000, 1000, 20)]
    [InlineData(-1920, 5, 300, 1030, -1900, 5)]
    public void PlaceButton_AnyMenu_DoesNotCoverIt(int x, int y, int width, int height, int pointerX, int pointerY)
    {
        var menu = new ScreenRect(x, y, width, height);
        var screen = x < 0 ? new ScreenRect(-1920, 0, 1920, 1040) : Screen;

        var (left, top) = ContextMenuPlacement.PlaceButton(menu, pointerX, pointerY, Width, Height, screen);

        var overlaps = left < menu.X + menu.Width && left + Width > menu.X && top < menu.Y + menu.Height && top + Height > menu.Y;
        Assert.False(overlaps);
        Assert.True(screen.Contains(left, top) && screen.Contains(left + Width - 1, top + Height - 1));
    }

    private static (int X, int Y) Place(ScreenRect menu, int pointerX, int pointerY) =>
        ContextMenuPlacement.PlaceButton(menu, pointerX, pointerY, Width, Height, Screen);
}
