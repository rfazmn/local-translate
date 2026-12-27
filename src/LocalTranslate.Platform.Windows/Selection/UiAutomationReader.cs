using System.Drawing;
using System.Runtime.InteropServices;
using LocalTranslate.Core.Selection;
using LocalTranslate.Core.Translation;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed class UiAutomationReader
{
    private const uint TimeoutMilliseconds = 800;
    private const int MaxParents = 6;
    private const string ChromiumClassPrefix = "Chrome_";
    private const string VisualStudioEditorClass = "WpfTextView";
    private const string ChromiumFramework = "Chrome";
    private const string ChromiumPdfViewer = "chrome-extension://mhjfbmdgcfjbbpaeojofohoefgiehjai/";

    private readonly Lazy<IUIAutomation2> _automation = new(() =>
    {
        var automation = (IUIAutomation2)new CUIAutomation8();
        automation.ConnectionTimeout = TimeoutMilliseconds;
        automation.TransactionTimeout = TimeoutMilliseconds;
        return automation;
    });

    public UiAutomationSelection Read()
    {
        try
        {
            var element = _automation.Value.GetFocusedElement();
            if (element is null)
            {
                return UiAutomationSelection.Unknown;
            }

            if (element.CurrentIsPassword)
            {
                return new UiAutomationSelection { IsPassword = true, IsFocusKnown = true };
            }

            var className = element.CurrentClassName.ToString() ?? "";
            var isInPdfViewer = IsInPdfViewer(element);
            var selection = new UiAutomationSelection
            {
                IsEmbeddedTerminal = IsEmbeddedTerminal(className),
                IsFocusKnown = !IsOuterChromiumWindow(className),
                HasLineNumbers = className == VisualStudioEditorClass,
                IsInPdfViewer = isInPdfViewer,
                IsReadOnly = isInPdfViewer || IsReadOnlyValue(element),
            };
            var walker = _automation.Value.ControlViewWalker;
            for (var depth = 0; element is not null && depth < MaxParents; depth++)
            {
                if (element.GetCurrentPattern(UIA_PATTERN_ID.UIA_TextPatternId) is IUIAutomationTextPattern pattern)
                {
                    var (text, bounds) = ReadSelection(pattern);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return selection with
                        {
                            Text = text,
                            Bounds = bounds,
                            IsFocusKnown = true,
                            IsReadOnly = IsReadOnlySelection(pattern) ?? selection.IsReadOnly,
                        };
                    }
                }

                element = walker.GetParentElement(element);
            }

            return selection;
        }
        catch (Exception e) when (IsUiAutomationError(e))
        {
            return UiAutomationSelection.Unknown;
        }
    }

    public MenuInspection InspectMenu(HWND focus)
    {
        try
        {
            var element = _automation.Value.GetFocusedElement();
            var menu = element is null ? null : FindMenu(element);
            var selection = menu is null ? FindSelection(element) : SelectionPresence.Unknown;
            if (selection == SelectionPresence.Unknown && !focus.IsNull)
            {
                selection = FindSelection(_automation.Value.ElementFromHandle(focus));
            }

            var isFocusKnown = element is not null && !IsOuterChromiumWindow(element.CurrentClassName.ToString());
            return new MenuInspection(menu is null ? null : BoundsOf(menu), selection, isFocusKnown);
        }
        catch (Exception e) when (IsUiAutomationError(e))
        {
            return MenuInspection.Unknown;
        }
    }

    public ScreenRect? FindMenuAt(int x, int y)
    {
        try
        {
            var element = _automation.Value.ElementFromPoint(new Point(x, y));
            for (var depth = 0; element is not null && depth < MaxParents; depth++)
            {
                if (element.CurrentControlType == UIA_CONTROLTYPE_ID.UIA_MenuControlTypeId)
                {
                    return BoundsOf(element);
                }

                element = _automation.Value.ControlViewWalker.GetParentElement(element);
            }

            return null;
        }
        catch (Exception e) when (IsUiAutomationError(e))
        {
            return null;
        }
    }

    public SelectionPresence FindSelectionNear(params ReadOnlySpan<(int X, int Y)> points)
    {
        try
        {
            foreach (var (x, y) in points)
            {
                var element = _automation.Value.ElementFromPoint(new Point(x, y));
                if (FindSelection(element) == SelectionPresence.Present || FindSelection(FindTextInside(element)) == SelectionPresence.Present)
                {
                    return SelectionPresence.Present;
                }
            }

            return SelectionPresence.None;
        }
        catch (Exception e) when (IsUiAutomationError(e))
        {
            return SelectionPresence.None;
        }
    }

    private IUIAutomationElement? FindTextInside(IUIAutomationElement? element)
    {
        if (element is null || element.CurrentControlType == UIA_CONTROLTYPE_ID.UIA_WindowControlTypeId)
        {
            return null;
        }

        var hasText = _automation.Value.CreatePropertyCondition(UIA_PROPERTY_ID.UIA_IsTextPatternAvailablePropertyId, true);
        return element.FindFirst(TreeScope.TreeScope_Descendants, hasText);
    }

    public bool IsMenuFocused()
    {
        try
        {
            return _automation.Value.GetFocusedElement() is { } element && FindMenu(element) is not null;
        }
        catch (Exception e) when (IsUiAutomationError(e))
        {
            return false;
        }
    }

    private IUIAutomationElement? FindMenu(IUIAutomationElement focused)
    {
        var element = focused;
        for (var depth = 0; element is not null && depth < MaxParents; depth++)
        {
            switch (element.CurrentControlType)
            {
                case UIA_CONTROLTYPE_ID.UIA_MenuControlTypeId:
                    return element;
                case UIA_CONTROLTYPE_ID.UIA_MenuItemControlTypeId:
                    element = _automation.Value.ControlViewWalker.GetParentElement(element);
                    break;
                default:
                    return null;
            }
        }

        return null;
    }

    private SelectionPresence FindSelection(IUIAutomationElement? element)
    {
        if (element is null)
        {
            return SelectionPresence.Unknown;
        }

        if (element.CurrentIsPassword)
        {
            return SelectionPresence.None;
        }

        var presence = SelectionPresence.Unknown;
        var walker = _automation.Value.ControlViewWalker;
        for (var depth = 0; element is not null && depth < MaxParents; depth++)
        {
            if (element.GetCurrentPattern(UIA_PATTERN_ID.UIA_TextPatternId) is IUIAutomationTextPattern pattern)
            {
                if (HasSelection(pattern))
                {
                    return SelectionPresence.Present;
                }

                presence = SelectionPresence.None;
            }

            element = walker.GetParentElement(element);
        }

        return presence;
    }

    private static bool HasSelection(IUIAutomationTextPattern pattern)
    {
        var ranges = pattern.GetSelection();
        for (var i = 0; ranges is not null && i < ranges.Length; i++)
        {
            if (!string.IsNullOrEmpty(ranges.GetElement(i).GetText(1).ToString()))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsInPdfViewer(IUIAutomationElement focused)
    {
        if (focused.CurrentFrameworkId.ToString() != ChromiumFramework)
        {
            return false;
        }

        IUIAutomationElement? element = focused;
        for (var depth = 0; element is not null && depth < MaxParents; depth++)
        {
            if (element.CurrentControlType == UIA_CONTROLTYPE_ID.UIA_DocumentControlTypeId
                && element.GetCurrentPattern(UIA_PATTERN_ID.UIA_ValuePatternId) is IUIAutomationValuePattern value
                && value.CurrentValue.ToString()?.StartsWith(ChromiumPdfViewer, StringComparison.Ordinal) == true)
            {
                return true;
            }

            element = _automation.Value.ControlViewWalker.GetParentElement(element);
        }

        return false;
    }

    private static bool IsReadOnlyValue(IUIAutomationElement element) =>
        element.GetCurrentPattern(UIA_PATTERN_ID.UIA_ValuePatternId) is IUIAutomationValuePattern value && value.CurrentIsReadOnly;

    private static bool? IsReadOnlySelection(IUIAutomationTextPattern pattern) =>
        pattern.GetSelection() is { Length: > 0 } ranges
            ? ranges.GetElement(0).GetAttributeValue(UIA_TEXTATTRIBUTE_ID.UIA_IsReadOnlyAttributeId) as bool?
            : null;

    private static ScreenRect? BoundsOf(IUIAutomationElement element)
    {
        var bounds = element.CurrentBoundingRectangle;
        return bounds.Width > 0 && bounds.Height > 0 ? new ScreenRect(bounds.left, bounds.top, bounds.Width, bounds.Height) : null;
    }

    private static (string Text, ScreenRect? Bounds) ReadSelection(IUIAutomationTextPattern pattern)
    {
        var ranges = pattern.GetSelection();
        if (ranges is null)
        {
            return ("", null);
        }

        var parts = new List<string>();
        ScreenRect? bounds = null;
        for (var i = 0; i < ranges.Length; i++)
        {
            var range = ranges.GetElement(i);
            var text = range.GetText(TranslationService.MaxTextLength + 1).ToString();
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            parts.Add(text);
            bounds ??= FirstToLastLine(range);
        }

        return (string.Join('\n', parts).Replace("\uFFFC", ""), bounds);
    }

    private static unsafe ScreenRect? FirstToLastLine(IUIAutomationTextRange range)
    {
        var array = range.GetBoundingRectangles();
        if (array is null)
        {
            return null;
        }

        try
        {
            var count = (int)array->rgsabound[0].cElements;
            if (count < 4)
            {
                return null;
            }

            var values = new ReadOnlySpan<double>(array->pvData, count);
            double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
            for (var i = 0; i + 3 < count; i += 4)
            {
                left = Math.Min(left, values[i]);
                top = Math.Min(top, values[i + 1]);
                right = Math.Max(right, values[i] + values[i + 2]);
                bottom = Math.Max(bottom, values[i + 1] + values[i + 3]);
            }

            return right > left && bottom > top
                ? new ScreenRect((int)left, (int)top, (int)(right - left), (int)(bottom - top))
                : null;
        }
        finally
        {
            global::Windows.Win32.PInvoke.SafeArrayDestroy(array);
        }
    }

    private static bool IsOuterChromiumWindow(string? className) => className?.StartsWith(ChromiumClassPrefix, StringComparison.Ordinal) == true;

    private static bool IsUiAutomationError(Exception e) =>
        e is COMException or InvalidOperationException or UnauthorizedAccessException or TimeoutException or ArgumentException;

    private static bool IsEmbeddedTerminal(string className) =>
        className.Contains("xterm", StringComparison.OrdinalIgnoreCase) || className.Contains("TermControl", StringComparison.OrdinalIgnoreCase);
}
