using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.Views;

public sealed class AreaWindow : Window
{
    private readonly PixelRect _bounds;

    public AreaWindow(Screen screen, AreaSelector selector)
    {
        _bounds = screen.Bounds;
        Title = "Local Translate: choose an area";
        WindowDecorations = WindowDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Cover(screen.Scaling);
        ScalingChanged += (_, _) => Cover(RenderScaling);
        Content = new Panel { Children = { selector, CreateHint() } };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Cancelled?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public event EventHandler? Cancelled;

    private void Cover(double scaling)
    {
        Position = _bounds.Position;
        (Width, Height) = (_bounds.Width / scaling, _bounds.Height / scaling);
    }

    private static Border CreateHint() => new()
    {
        Background = new SolidColorBrush(Colors.Black, 0.75),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16, 8),
        Margin = new Thickness(0, 24, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Top,
        IsHitTestVisible = false,
        Child = new TextBlock { Text = Texts.Get("Draw a box around the text. Esc cancels."), Foreground = Brushes.White, FontSize = 14 },
    };
}
