using LocalTranslate.Core.Selection;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed record MenuInspection(ScreenRect? Menu, SelectionPresence Selection, bool IsFocusKnown)
{
    public static MenuInspection Unknown { get; } = new(null, SelectionPresence.Unknown, false);
}
