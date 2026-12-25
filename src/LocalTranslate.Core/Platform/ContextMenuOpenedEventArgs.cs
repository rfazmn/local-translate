using LocalTranslate.Core.Selection;

namespace LocalTranslate.Core.Platform;

public sealed class ContextMenuOpenedEventArgs(ScreenRect menu, int pointerX, int pointerY) : EventArgs
{
    public ScreenRect Menu => menu;
    public int PointerX => pointerX;
    public int PointerY => pointerY;
}
