using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Input;

internal static class KeyboardInput
{
    public static bool IsDown(VIRTUAL_KEY key) => (PInvoke.GetAsyncKeyState((int)key) & 0x8000) != 0;

    public static void Press(params ReadOnlySpan<VIRTUAL_KEY> keys)
    {
        var inputs = new INPUT[keys.Length * 2];
        for (var i = 0; i < keys.Length; i++)
        {
            inputs[i] = Key(keys[i], false);
            inputs[^(i + 1)] = Key(keys[i], true);
        }

        _ = PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>());
    }

    private static INPUT Key(VIRTUAL_KEY key, bool up)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_KEYBOARD };
        input.Anonymous.ki.wVk = key;
        input.Anonymous.ki.dwFlags = up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : default;
        return input;
    }
}
