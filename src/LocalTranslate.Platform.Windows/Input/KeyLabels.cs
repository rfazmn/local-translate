using System.Globalization;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Input;

public sealed class KeyLabels : IKeyLabels
{
    private const uint CharacterBits = 0xFFFF;

    public string Describe(HotkeyGesture gesture)
    {
        var text = gesture.ToString();
        if (!gesture.Key.StartsWith("Oem", StringComparison.Ordinal))
        {
            return text;
        }

        var character = (char)(PInvoke.MapVirtualKey(VirtualKeys.Get(gesture.Key), MAP_VIRTUAL_KEY_TYPE.MAPVK_VK_TO_CHAR) & CharacterBits);
        return character == 0 || char.IsControl(character)
            ? text
            : text[..^gesture.Key.Length] + char.ToUpper(character, CultureInfo.CurrentCulture);
    }
}
