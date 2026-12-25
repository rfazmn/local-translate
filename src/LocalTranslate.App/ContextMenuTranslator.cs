using Avalonia.Threading;
using LocalTranslate.App.Views;
using LocalTranslate.Core.Platform;

namespace LocalTranslate.App;

public sealed class ContextMenuTranslator : IDisposable
{
    private readonly AppServices _services;
    private readonly Func<Task> _translate;
    private ContextMenuButtonWindow? _button;

    public ContextMenuTranslator(AppServices services, Func<Task> translate)
    {
        _services = services;
        _translate = translate;
        _services.ContextMenu.Opened += OnMenuOpened;
        _services.ContextMenu.Closed += OnMenuClosed;
    }

    private void OnMenuOpened(object? sender, ContextMenuOpenedEventArgs e) => Dispatcher.UIThread.Post(() => Show(e));

    private void OnMenuClosed(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Hide);

    private void Show(ContextMenuOpenedEventArgs menu)
    {
        _button ??= new ContextMenuButtonWindow(_services.PopupDismissal, Hide, () => _ = TranslateAsync());
        _button.ShowFor(menu);
    }

    private void Hide() => _button?.HidePopup();

    private async Task TranslateAsync()
    {
        Hide();
        await _services.ContextMenu.CloseMenuAsync();
        await _translate();
    }

    public void Dispose()
    {
        _services.ContextMenu.Opened -= OnMenuOpened;
        _services.ContextMenu.Closed -= OnMenuClosed;
        _button?.Close();
    }
}
