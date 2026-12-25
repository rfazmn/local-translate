using System.Collections.Frozen;
using System.Globalization;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Input;

internal static class VirtualKeys
{
    private static readonly FrozenDictionary<string, VIRTUAL_KEY> Named = new Dictionary<string, VIRTUAL_KEY>
    {
        ["Pause"] = VIRTUAL_KEY.VK_PAUSE,
        ["ScrollLock"] = VIRTUAL_KEY.VK_SCROLL,
        ["PrintScreen"] = VIRTUAL_KEY.VK_SNAPSHOT,
        ["NumAdd"] = VIRTUAL_KEY.VK_ADD,
        ["NumSubtract"] = VIRTUAL_KEY.VK_SUBTRACT,
        ["NumMultiply"] = VIRTUAL_KEY.VK_MULTIPLY,
        ["NumDivide"] = VIRTUAL_KEY.VK_DIVIDE,
        ["NumDecimal"] = VIRTUAL_KEY.VK_DECIMAL,
        ["Space"] = VIRTUAL_KEY.VK_SPACE,
        ["Enter"] = VIRTUAL_KEY.VK_RETURN,
        ["Tab"] = VIRTUAL_KEY.VK_TAB,
        ["Backspace"] = VIRTUAL_KEY.VK_BACK,
        ["Insert"] = VIRTUAL_KEY.VK_INSERT,
        ["Delete"] = VIRTUAL_KEY.VK_DELETE,
        ["Home"] = VIRTUAL_KEY.VK_HOME,
        ["End"] = VIRTUAL_KEY.VK_END,
        ["PageUp"] = VIRTUAL_KEY.VK_PRIOR,
        ["PageDown"] = VIRTUAL_KEY.VK_NEXT,
        ["Up"] = VIRTUAL_KEY.VK_UP,
        ["Down"] = VIRTUAL_KEY.VK_DOWN,
        ["Left"] = VIRTUAL_KEY.VK_LEFT,
        ["Right"] = VIRTUAL_KEY.VK_RIGHT,
        ["OemPlus"] = VIRTUAL_KEY.VK_OEM_PLUS,
        ["OemComma"] = VIRTUAL_KEY.VK_OEM_COMMA,
        ["OemMinus"] = VIRTUAL_KEY.VK_OEM_MINUS,
        ["OemPeriod"] = VIRTUAL_KEY.VK_OEM_PERIOD,
        ["Oem1"] = VIRTUAL_KEY.VK_OEM_1,
        ["Oem2"] = VIRTUAL_KEY.VK_OEM_2,
        ["Oem3"] = VIRTUAL_KEY.VK_OEM_3,
        ["Oem4"] = VIRTUAL_KEY.VK_OEM_4,
        ["Oem5"] = VIRTUAL_KEY.VK_OEM_5,
        ["Oem6"] = VIRTUAL_KEY.VK_OEM_6,
        ["Oem7"] = VIRTUAL_KEY.VK_OEM_7,
        ["Oem8"] = VIRTUAL_KEY.VK_OEM_8,
        ["Oem102"] = VIRTUAL_KEY.VK_OEM_102,
    }.ToFrozenDictionary();

    public static uint Get(string key)
    {
        if (Named.TryGetValue(key, out var named))
        {
            return (uint)named;
        }

        return key.Length == 1 ? key[0]
            : key[0] == 'F' ? (uint)VIRTUAL_KEY.VK_F1 + Number(key.AsSpan(1)) - 1
            : (uint)VIRTUAL_KEY.VK_NUMPAD0 + Number(key.AsSpan(3));
    }

    private static uint Number(ReadOnlySpan<char> digits) => uint.Parse(digits, CultureInfo.InvariantCulture);
}
