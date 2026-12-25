using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Selection;

namespace LocalTranslate.App.Views;

public abstract class OverlayWindow : Window
{
    private const uint NoActivateStyle = 0x08000000;
    private const uint ToolWindowStyle = 0x00000080;

    private readonly IPopupDismissal? _dismissal;
    private readonly Action? _dismiss;
    private IDisposable? _dismissWatcher;
    private volatile object _bounds = new ScreenRect();

    protected OverlayWindow()
    {
    }

    protected OverlayWindow(IPopupDismissal? dismissal, Action? dismiss)
    {
        _dismissal = dismissal;
        _dismiss = dismiss;
        Win32Properties.AddWindowStylesCallback(this, (style, extendedStyle) => (style, extendedStyle | NoActivateStyle | ToolWindowStyle));
        SizeChanged += (_, _) => Reposition();
    }

    protected ScreenRect Anchor { get; private set; }

    public void HidePopup()
    {
        _dismissWatcher?.Dispose();
        _dismissWatcher = null;
        Hide();
    }

    protected void ShowOverlay(ScreenRect anchor)
    {
        _dismissWatcher?.Dispose();
        Anchor = anchor;
        Position = new PixelPoint(anchor.X, anchor.Y);
        Show();
        Reposition();
        IDisposable? watcher = null;
        watcher = _dismissWatcher = _dismissal?.Watch(() => (ScreenRect)_bounds, () => Dispatcher.UIThread.Post(() =>
        {
            if (_dismissWatcher == watcher)
            {
                _dismiss?.Invoke();
            }
        }));
    }

    protected abstract (int X, int Y) Place(int width, int height, ScreenRect workArea);

    private void Reposition()
    {
        var screen = Screens.ScreenFromPoint(new PixelPoint(Anchor.X, Anchor.Y)) ?? Screens.Primary;
        if (screen is null)
        {
            return;
        }

        var shadow = (Content as Control)?.Margin ?? default;
        var offset = PixelPoint.FromPoint(new Point(shadow.Left, shadow.Top), RenderScaling);
        var size = PixelSize.FromSize(ClientSize.Deflate(shadow), RenderScaling);
        var area = screen.WorkingArea;
        var (x, y) = Place(size.Width, size.Height, new ScreenRect(area.X, area.Y, area.Width, area.Height));
        Position = new PixelPoint(x, y) - offset;
        _bounds = new ScreenRect(x, y, size.Width, size.Height);
    }
}
