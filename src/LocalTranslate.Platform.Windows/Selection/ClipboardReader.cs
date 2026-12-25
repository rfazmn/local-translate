using LocalTranslate.Core.Selection;
using LocalTranslate.Platform.Windows.Input;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed class ClipboardReader(ClipboardAccess clipboard, ILogger logger)
{
    private static readonly TimeSpan CopyTimeout = TimeSpan.FromMilliseconds(700);

    public async Task<(SelectionStatus Status, string Text)> ReadAsync(TargetWindow target, CancellationToken cancellationToken)
    {
        if (!await ClipboardAccess.WaitForKeyReleaseAsync(cancellationToken).ConfigureAwait(false))
        {
            return (SelectionStatus.KeysHeld, "");
        }

        var (opened, snapshot) = await clipboard.UseAsync(ClipboardSnapshot.Capture).ConfigureAwait(false);
        if (!opened || snapshot is null)
        {
            return (SelectionStatus.ClipboardUnavailable, "");
        }

        if (!target.IsInForeground)
        {
            return (SelectionStatus.NothingSelected, "");
        }

        var before = PInvoke.GetClipboardSequenceNumber();
        KeyboardInput.Press(VIRTUAL_KEY.VK_CONTROL, VIRTUAL_KEY.VK_C);

        if (!await ClipboardAccess.WaitUntilAsync(() => PInvoke.GetClipboardSequenceNumber() != before, CopyTimeout, CancellationToken.None).ConfigureAwait(false))
        {
            return (SelectionStatus.NothingSelected, "");
        }

        var (_, copied) = await clipboard.UseAsync(() => (Text: ClipboardSnapshot.ReadText(), Sequence: PInvoke.GetClipboardSequenceNumber())).ConfigureAwait(false);
        var (restored, complete) = await clipboard.UseAsync(() =>
            copied.Sequence != 0 && PInvoke.GetClipboardSequenceNumber() != copied.Sequence || snapshot.Restore()).ConfigureAwait(false);
        if (!restored || !complete)
        {
            logger.LogWarning("The previous clipboard contents could not be fully restored");
        }

        return string.IsNullOrWhiteSpace(copied.Text) ? (SelectionStatus.NothingSelected, "") : (SelectionStatus.Success, copied.Text);
    }
}
