using LocalTranslate.Core.Selection;
using LocalTranslate.Core.Settings;
using LocalTranslate.Platform.Windows.Input;
using Microsoft.Extensions.Logging;
using Windows.Win32;

namespace LocalTranslate.Platform.Windows.Selection;

public sealed class WindowsSelectionReader(MessageThread messages, ISettingsStore settings, ILogger<WindowsSelectionReader> logger)
    : ISelectionReader, ISelectionReplacer
{
    private const int ChromiumRetries = 6;
    private static readonly TimeSpan ChromiumRetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan UiAutomationTimeout = TimeSpan.FromSeconds(1.5);

    private readonly UiAutomationReader _uiAutomation = new();
    private readonly ClipboardReader _clipboard = new(new ClipboardAccess(messages), logger);
    private readonly ClipboardPaster _paster = new(messages, new ClipboardAccess(messages), logger);

    public async Task<SelectionResult> ReadAsync(CancellationToken cancellationToken)
    {
        var pointer = PointerPosition();
        var target = TargetWindow.FromForeground();
        if (target is null)
        {
            return Failed(SelectionStatus.NothingSelected);
        }

        if (target.IsElevated)
        {
            return Failed(SelectionStatus.ElevatedTarget);
        }

        var selection = await ReadWithUiAutomationAsync(target, cancellationToken).ConfigureAwait(false);
        if (selection.IsPassword)
        {
            return Failed(SelectionStatus.PasswordField);
        }

        var isTerminal = target.IsTerminal || selection.IsEmbeddedTerminal || (target.MayHostTerminal && !selection.IsFocusKnown);
        var useClipboard = settings.Current.UseClipboardFallback;
        if (selection.HasText && (selection.IsExact || !useClipboard))
        {
            return FromUiAutomation();
        }

        if (isTerminal)
        {
            return Failed(SelectionStatus.TerminalUnsupported);
        }

        if (!useClipboard)
        {
            return Failed(SelectionStatus.NothingSelected);
        }

        var (status, text) = await _clipboard.ReadAsync(target, cancellationToken).ConfigureAwait(false);
        if (status != SelectionStatus.Success && selection.HasText && !selection.IsInPdfViewer)
        {
            return FromUiAutomation();
        }

        return Log(new SelectionResult(status, text, SelectionMethod.Clipboard, selection.Bounds ?? pointer, target.Id,
            CanReplace: !selection.IsReadOnly && !ReplacementText.LooksLikeCopiedLine(text)));

        SelectionResult FromUiAutomation() =>
            Log(new SelectionResult(SelectionStatus.Success, selection.Text, SelectionMethod.UiAutomation, selection.Bounds ?? pointer, target.Id,
                CanReplace: !selection.IsReadOnly && !isTerminal && !selection.HasLineNumbers));

        SelectionResult Failed(SelectionStatus status) => Log(new SelectionResult(status, "", SelectionMethod.None, pointer));

        SelectionResult Log(SelectionResult result)
        {
            logger.LogInformation("Selection in {Process}: {Status} via {Method}, {Length} characters",
                target?.ProcessName ?? "(none)", result.Status, result.Method, result.Text.Length);
            return result;
        }
    }

    public async Task<ReplaceStatus> ReplaceAsync(SelectionResult selection, string text, CancellationToken cancellationToken)
    {
        var status = await CheckAndPasteAsync().ConfigureAwait(false);
        logger.LogInformation("Replacing the selection: {Status}, {Length} characters", status, text.Length);
        return status;

        async Task<ReplaceStatus> CheckAndPasteAsync()
        {
            if (!selection.CanReplace)
            {
                return ReplaceStatus.NotReplaceable;
            }

            await TargetWindow.LeaveOwnWindowAsync(selection.WindowId, cancellationToken).ConfigureAwait(false);
            var current = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (current.Status == SelectionStatus.KeysHeld)
            {
                return ReplaceStatus.KeysHeld;
            }

            var isSame = current.Status == SelectionStatus.Success && current.WindowId == selection.WindowId && current.Text == selection.Text;
            return isSame && current.CanReplace && TargetWindow.FromForeground() is { } target && target.Id == selection.WindowId
                ? await _paster.PasteAsync(target, text.ReplaceLineEndings("\r\n"), cancellationToken).ConfigureAwait(false)
                : ReplaceStatus.SelectionChanged;
        }
    }

    private async Task<UiAutomationSelection> ReadWithUiAutomationAsync(TargetWindow target, CancellationToken cancellationToken)
    {
        try
        {
            var selection = await ReadOnceAsync().ConfigureAwait(false);
            for (var retry = 0; retry < ChromiumRetries && target.IsChromium && !selection.IsFocusKnown; retry++)
            {
                await Task.Delay(ChromiumRetryDelay, cancellationToken).ConfigureAwait(false);
                selection = await ReadOnceAsync().ConfigureAwait(false);
            }

            return selection;
        }
        catch (TimeoutException)
        {
            logger.LogWarning("UI Automation timed out in {Process}", target.ProcessName);
            return UiAutomationSelection.Unknown;
        }

        Task<UiAutomationSelection> ReadOnceAsync() =>
            Task.Run(_uiAutomation.Read, cancellationToken).WaitAsync(UiAutomationTimeout, cancellationToken);
    }

    private static ScreenRect PointerPosition() =>
        PInvoke.GetCursorPos(out var point) ? new ScreenRect(point.X, point.Y, 1, 1) : default;
}
