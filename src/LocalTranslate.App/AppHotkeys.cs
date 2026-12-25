using LocalTranslate.Core.Platform;
using LocalTranslate.Platform.Windows.Input;

namespace LocalTranslate.App;

public sealed class AppHotkeys(MessageThread messages) : IDisposable
{
    public IGlobalHotkey Translate { get; } = new GlobalHotkey(messages);
    public IGlobalHotkey Replace { get; } = new GlobalHotkey(messages);
    public IGlobalHotkey Area { get; } = new GlobalHotkey(messages);
    public IGlobalHotkey ReadAloud { get; } = new GlobalHotkey(messages);
    public IGlobalHotkey Open { get; } = new GlobalHotkey(messages);

    public void Dispose()
    {
        Translate.Dispose();
        Replace.Dispose();
        Area.Dispose();
        ReadAloud.Dispose();
        Open.Dispose();
    }
}
