using Avalonia.Interactivity;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Selection;

namespace LocalTranslate.App.Views;

public sealed partial class ContextMenuButtonWindow : OverlayWindow
{
    private readonly Action? _translate;
    private ContextMenuOpenedEventArgs? _menu;

    public ContextMenuButtonWindow() => InitializeComponent();

    public ContextMenuButtonWindow(IPopupDismissal dismissal, Action dismiss, Action translate) : base(dismissal, dismiss)
    {
        _translate = translate;
        InitializeComponent();
    }

    public void ShowFor(ContextMenuOpenedEventArgs menu)
    {
        _menu = menu;
        ShowOverlay(new ScreenRect(menu.PointerX, menu.PointerY, 1, 1));
    }

    protected override (int X, int Y) Place(int width, int height, ScreenRect workArea) => _menu is null
        ? (Anchor.X, Anchor.Y)
        : ContextMenuPlacement.PlaceButton(_menu.Menu, _menu.PointerX, _menu.PointerY, width, height, workArea);

    private void OnTranslate(object? sender, RoutedEventArgs e) => _translate?.Invoke();
}
