using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Input;

public sealed class GlobalHotkey : IGlobalHotkey
{
    private static int _lastId;

    private readonly int _id = Interlocked.Increment(ref _lastId);
    private readonly int _altGrId = Interlocked.Increment(ref _lastId);
    private readonly MessageThread _messages;
    private HotkeyGesture? _active;

    public GlobalHotkey(MessageThread messages)
    {
        _messages = messages;
        _messages.HotkeyPressed += OnHotkey;
    }

    public event EventHandler? Pressed;

    public void Release() => _messages.InvokeAsync(() =>
    {
        Unregister();
        _active = null;
        return true;
    }).GetAwaiter().GetResult();

    public bool TryRegister(HotkeyGesture gesture) => _messages.InvokeAsync(() =>
    {
        if (_active == gesture)
        {
            return true;
        }

        Unregister();

        if (Register(gesture))
        {
            _active = gesture;
            return true;
        }

        if (_active is not null && !Register(_active))
        {
            _active = null;
        }

        return false;
    }).GetAwaiter().GetResult();

    private bool Register(HotkeyGesture gesture)
    {
        if (!Register(_id, gesture))
        {
            return false;
        }

        if (gesture.AltGrVariant is { } variant)
        {
            Register(_altGrId, variant);
        }

        return true;
    }

    private bool Register(int id, HotkeyGesture gesture)
    {
        var modifiers = HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            modifiers |= HOT_KEY_MODIFIERS.MOD_ALT;
        }

        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            modifiers |= HOT_KEY_MODIFIERS.MOD_CONTROL;
        }

        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            modifiers |= HOT_KEY_MODIFIERS.MOD_SHIFT;
        }

        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            modifiers |= HOT_KEY_MODIFIERS.MOD_WIN;
        }

        return PInvoke.RegisterHotKey(_messages.Window, id, modifiers, VirtualKeys.Get(gesture.Key));
    }

    private void Unregister()
    {
        PInvoke.UnregisterHotKey(_messages.Window, _id);
        PInvoke.UnregisterHotKey(_messages.Window, _altGrId);
    }

    private void OnHotkey(int id)
    {
        if (id == _id || id == _altGrId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        _messages.HotkeyPressed -= OnHotkey;
        _ = _messages.InvokeAsync(() =>
        {
            Unregister();
            return true;
        });
    }
}
