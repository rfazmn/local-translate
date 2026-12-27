using LocalTranslate.Core.Selection;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed record UiAutomationSelection
{
    public static UiAutomationSelection Unknown { get; } = new();

    public string Text { get; init; } = "";
    public ScreenRect? Bounds { get; init; }
    public bool IsPassword { get; init; }
    public bool IsEmbeddedTerminal { get; init; }
    public bool IsFocusKnown { get; init; }
    public bool HasLineNumbers { get; init; }
    public bool IsInPdfViewer { get; init; }
    public bool IsReadOnly { get; init; }
    public bool IsExact => !HasLineNumbers && !IsInPdfViewer;
    public bool HasText => !string.IsNullOrWhiteSpace(Text);
}
