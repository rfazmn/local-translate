namespace LocalTranslate.Core.Selection;

public static class ContextMenuPlacement
{
    private const int Gap = 4;
    private const int EdgeTolerance = 10;
    private const int CornerDistance = 48;

    public static bool IsOpenedAt(ScreenRect menu, int pointerX, int pointerY)
    {
        var (right, bottom) = (menu.X + menu.Width, menu.Y + menu.Height);
        var isInside = pointerX >= menu.X - EdgeTolerance && pointerX <= right + EdgeTolerance
            && pointerY >= menu.Y - EdgeTolerance && pointerY <= bottom + EdgeTolerance;
        return isInside
            && Math.Min(Math.Abs(pointerX - menu.X), Math.Abs(pointerX - right)) <= CornerDistance
            && Math.Min(Math.Abs(pointerY - menu.Y), Math.Abs(pointerY - bottom)) <= CornerDistance;
    }

    public static (int X, int Y) PlaceButton(ScreenRect menu, int pointerX, int pointerY, int width, int height, ScreenRect workArea)
    {
        var (right, bottom) = (menu.X + menu.Width, menu.Y + menu.Height);
        var x = Clamp(pointerX, workArea.X, workArea.X + workArea.Width - width);
        var y = Clamp(pointerY, workArea.Y, workArea.Y + workArea.Height - height);
        var above = (X: x, Y: menu.Y - Gap - height);
        var below = (X: x, Y: bottom + Gap);
        var isNearTop = Math.Abs(pointerY - menu.Y) <= Math.Abs(pointerY - bottom);
        (int X, int Y)[] candidates =
        [
            isNearTop ? above : below,
            isNearTop ? below : above,
            (right + Gap, y),
            (menu.X - Gap - width, y),
        ];
        foreach (var candidate in candidates)
        {
            if (candidate.X >= workArea.X && candidate.X + width <= workArea.X + workArea.Width
                && candidate.Y >= workArea.Y && candidate.Y + height <= workArea.Y + workArea.Height)
            {
                return candidate;
            }
        }

        return (x, workArea.Y);
    }

    private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(value, max));
}
