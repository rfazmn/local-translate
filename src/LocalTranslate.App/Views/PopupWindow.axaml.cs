using Avalonia.Interactivity;
using LocalTranslate.App.ViewModels;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Selection;

namespace LocalTranslate.App.Views;

public sealed partial class PopupWindow : OverlayWindow
{
    public PopupWindow() => InitializeComponent();

    public PopupWindow(IPopupDismissal dismissal, Action dismiss) : base(dismissal, dismiss) => InitializeComponent();

    public void ShowAt(ScreenRect anchor) => ShowOverlay(anchor);

    protected override (int X, int Y) Place(int width, int height, ScreenRect workArea) =>
        PopupPlacement.Place(Anchor, width, height, workArea);

    private async void OnCopy(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PopupViewModel popup || Clipboard is null)
        {
            return;
        }

        popup.ShowCopied(await Clipboard.TryCopyAsync(popup.TranslatedText));
    }
}
