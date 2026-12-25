using System.Collections.Frozen;

namespace LocalTranslate.Core.Settings;

public static class HotkeyKeys
{
    private static readonly FrozenSet<string> UsableAlone =
        Enumerable.Range(1, 24).Select(n => $"F{n}").Concat(["Pause", "ScrollLock", "PrintScreen"]).ToFrozenSet();

    private static readonly FrozenDictionary<string, string> Names = Enumerable.Range('A', 26).Concat(Enumerable.Range('0', 10)).Select(c => ((char)c).ToString())
        .Concat(UsableAlone)
        .Concat(Enumerable.Range(0, 10).Select(n => $"Num{n}"))
        .Concat(["NumAdd", "NumSubtract", "NumMultiply", "NumDivide", "NumDecimal"])
        .Concat(["Space", "Enter", "Tab", "Backspace", "Insert", "Delete", "Home", "End", "PageUp", "PageDown", "Up", "Down", "Left", "Right"])
        .Concat(["OemPlus", "OemComma", "OemMinus", "OemPeriod", "Oem1", "Oem2", "Oem3", "Oem4", "Oem5", "Oem6", "Oem7", "Oem8", "Oem102"])
        .ToFrozenDictionary(name => name, StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<string> All => Names.Values;

    public static string? Find(string name) => Names.GetValueOrDefault(name);

    public static bool CanBeUsedAlone(string name) => UsableAlone.Contains(name);
}
