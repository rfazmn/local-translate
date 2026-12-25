using System.Diagnostics.CodeAnalysis;

namespace LocalTranslate.Core.Settings;

public sealed record HotkeyGesture(HotkeyModifiers Modifiers, string Key)
{
    public static HotkeyGesture Default { get; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "C");
    public static HotkeyGesture DefaultOpen { get; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "O");
    public static HotkeyGesture DefaultArea { get; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "S");
    public static HotkeyGesture DefaultReadAloud { get; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V");
    public static HotkeyGesture DefaultReplace { get; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "A");

    private static readonly (HotkeyModifiers Flag, string Name)[] Names =
    [
        (HotkeyModifiers.Win, "Win"),
        (HotkeyModifiers.Control, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift"),
    ];

    public HotkeyProblem? Problem
    {
        get
        {
            var isTyping = (Modifiers & ~HotkeyModifiers.Shift) == 0 && !HotkeyKeys.CanBeUsedAlone(Key);
            var isCopyOrPaste = Modifiers == HotkeyModifiers.Control && (Key is "C" or "V");
            return isTyping ? HotkeyProblem.TypingKey : isCopyOrPaste ? HotkeyProblem.CopyOrPaste : null;
        }
    }

    public bool TakesOverAppShortcut =>
        Modifiers is HotkeyModifiers.Control or HotkeyModifiers.Alt or (HotkeyModifiers.Control | HotkeyModifiers.Shift);

    public bool ConflictsWithAltGr =>
        Modifiers.HasFlag(HotkeyModifiers.Control | HotkeyModifiers.Alt) && !Modifiers.HasFlag(HotkeyModifiers.Win);

    public HotkeyGesture? AltGrVariant =>
        Modifiers.HasFlag(HotkeyModifiers.Win | HotkeyModifiers.Alt) && !Modifiers.HasFlag(HotkeyModifiers.Control)
            ? this with { Modifiers = Modifiers | HotkeyModifiers.Control }
            : null;

    public override string ToString() =>
        string.Join('+', Names.Where(n => Modifiers.HasFlag(n.Flag)).Select(n => n.Name).Append(Key));

    public static bool TryParse(string? text, [NotNullWhen(true)] out HotkeyGesture? gesture)
    {
        gesture = null;
        var parts = (text ?? "").Split('+', StringSplitOptions.TrimEntries);
        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var match = Names.FirstOrDefault(n => n.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
            if (match.Name is null)
            {
                return false;
            }

            modifiers |= match.Flag;
        }

        if (HotkeyKeys.Find(parts[^1]) is not { } key)
        {
            return false;
        }

        gesture = new HotkeyGesture(modifiers, key);
        return gesture.Problem is null;
    }
}
