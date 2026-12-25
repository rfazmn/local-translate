using LocalTranslate.Core.Settings;

namespace LocalTranslate.Core.Platform;

public interface IGlobalHotkey : IDisposable
{
    event EventHandler? Pressed;

    bool TryRegister(HotkeyGesture gesture);
    void Release();
}
