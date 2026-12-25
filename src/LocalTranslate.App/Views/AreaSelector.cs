using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace LocalTranslate.App.Views;

public sealed class AreaSelector : Control
{
    private const double MinimumSize = 6;

    private static readonly IBrush Shade = new SolidColorBrush(Colors.Black, 0.45);
    private static readonly Pen Outline = new(Brushes.White, 1.5);

    private readonly Bitmap _screen;
    private readonly PixelRect _part;
    private Point? _start;
    private Rect _box;

    public AreaSelector(Bitmap screen, PixelRect part)
    {
        _screen = screen;
        _part = part;
        Cursor = new Cursor(StandardCursorType.Cross);
        ClipToBounds = true;
    }

    public event EventHandler<PixelRect>? Selected;
    public event EventHandler? Cancelled;

    public override void Render(DrawingContext context)
    {
        var all = new Rect(Bounds.Size);
        context.DrawImage(_screen, _part.ToRect(1), all);
        context.FillRectangle(Shade, new Rect(0, 0, all.Width, _box.Top));
        context.FillRectangle(Shade, new Rect(0, _box.Bottom, all.Width, Math.Max(0, all.Height - _box.Bottom)));
        context.FillRectangle(Shade, new Rect(0, _box.Top, _box.Left, _box.Height));
        context.FillRectangle(Shade, new Rect(_box.Right, _box.Top, Math.Max(0, all.Width - _box.Right), _box.Height));
        if (_box.Width > 0 && _box.Height > 0)
        {
            context.DrawRectangle(Outline, _box);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            Cancelled?.Invoke(this, EventArgs.Empty);
            return;
        }

        _start = e.GetPosition(this);
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_start is { } start)
        {
            _box = new Rect(start, e.GetPosition(this)).Normalize().Intersect(new Rect(Bounds.Size));
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_start is null)
        {
            return;
        }

        _start = null;
        if (_box.Width < MinimumSize || _box.Height < MinimumSize)
        {
            _box = default;
            InvalidateVisual();
            return;
        }

        var (across, down) = (_part.Width / Bounds.Width, _part.Height / Bounds.Height);
        Selected?.Invoke(this, new PixelRect(
            _part.X + (int)(_box.X * across), _part.Y + (int)(_box.Y * down), (int)Math.Ceiling(_box.Width * across), (int)Math.Ceiling(_box.Height * down)));
    }
}
