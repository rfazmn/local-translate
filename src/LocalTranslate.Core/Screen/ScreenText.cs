using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Screen;

public sealed record ScreenText(ScreenTextStatus Status, string Text = "", Language? Missing = null);
