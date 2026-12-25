using Avalonia.Input;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.App.Views;

public static class PressedKeys
{
    public static string? NameOf(Key key) => key switch
    {
        >= Key.A and <= Key.Z => key.ToString(),
        >= Key.D0 and <= Key.D9 => key.ToString()[1..],
        >= Key.NumPad0 and <= Key.NumPad9 => "Num" + key.ToString()[6..],
        >= Key.F1 and <= Key.F24 => key.ToString(),
        Key.Add or Key.Subtract or Key.Multiply or Key.Divide or Key.Decimal => "Num" + key,
        Key.Pause => "Pause",
        Key.Scroll => "ScrollLock",
        Key.PrintScreen => "PrintScreen",
        Key.Enter => "Enter",
        Key.Back => "Backspace",
        Key.PageUp => "PageUp",
        Key.PageDown => "PageDown",
        Key.Space or Key.Tab or Key.Insert or Key.Delete or Key.Home or Key.End or Key.Up or Key.Down or Key.Left or Key.Right => key.ToString(),
        Key.OemPlus => "OemPlus",
        Key.OemComma => "OemComma",
        Key.OemMinus => "OemMinus",
        Key.OemPeriod => "OemPeriod",
        Key.OemSemicolon => "Oem1",
        Key.OemQuestion => "Oem2",
        Key.OemTilde => "Oem3",
        Key.OemOpenBrackets => "Oem4",
        Key.OemPipe => "Oem5",
        Key.OemCloseBrackets => "Oem6",
        Key.OemQuotes => "Oem7",
        Key.Oem8 => "Oem8",
        Key.OemBackslash => "Oem102",
        _ => null,
    };

    public static HotkeyModifiers Convert(KeyModifiers modifiers, bool isRightAltDown)
    {
        var result = HotkeyModifiers.None;
        if (modifiers.HasFlag(KeyModifiers.Meta))
        {
            result |= HotkeyModifiers.Win;
        }

        if (modifiers.HasFlag(KeyModifiers.Control) && !(isRightAltDown && modifiers.HasFlag(KeyModifiers.Meta)))
        {
            result |= HotkeyModifiers.Control;
        }

        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            result |= HotkeyModifiers.Alt;
        }

        return modifiers.HasFlag(KeyModifiers.Shift) ? result | HotkeyModifiers.Shift : result;
    }
}
