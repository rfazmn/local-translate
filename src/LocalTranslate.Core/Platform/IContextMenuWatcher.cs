namespace LocalTranslate.Core.Platform;

public interface IContextMenuWatcher : IDisposable
{
    event EventHandler<ContextMenuOpenedEventArgs>? Opened;
    event EventHandler? Closed;

    void SetEnabled(bool enabled);
    Task CloseMenuAsync();
}
