namespace LocalTranslate.Core.Selection;

public static class PopupPlacement
{
    private const int Gap = 8;

    public static (int X, int Y) Place(ScreenRect anchor, int width, int height, ScreenRect workArea)
    {
        var below = anchor.Y + anchor.Height + Gap;
        var above = anchor.Y - Gap - height;
        var bottom = workArea.Y + workArea.Height;
        var y = below + height <= bottom || above < workArea.Y ? below : above;
        return (Clamp(anchor.X, workArea.X, workArea.X + workArea.Width - width), Clamp(y, workArea.Y, bottom - height));
    }

    private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(value, max));
}
