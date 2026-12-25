namespace LocalTranslate.Core.Selection;

public sealed record SelectionResult(
    SelectionStatus Status, string Text, SelectionMethod Method, ScreenRect Anchor, long WindowId = 0, bool CanReplace = false);
