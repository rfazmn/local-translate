using LocalTranslate.Core.Selection;
using LocalTranslate.Platform.Windows.Input;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed class ClipboardPaster(MessageThread messages, ClipboardAccess clipboard, ILogger logger)
{
    private static readonly TimeSpan PasteTimeout = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(250);

    public async Task<ReplaceStatus> PasteAsync(TargetWindow target, string text, CancellationToken cancellationToken)
    {
        if (!await ClipboardAccess.WaitForKeyReleaseAsync(cancellationToken).ConfigureAwait(false))
        {
            return ReplaceStatus.KeysHeld;
        }

        var (opened, snapshot) = await clipboard.UseAsync(ClipboardSnapshot.Capture).ConfigureAwait(false);
        if (!opened || snapshot is null)
        {
            return ReplaceStatus.ClipboardUnavailable;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var readByTarget = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        messages.ClipboardTextRequested += OnTextRequested;
        try
        {
            var (_, offered) = await clipboard.UseAsync(ClipboardSnapshot.OfferText).ConfigureAwait(false);
            if (!offered)
            {
                return ReplaceStatus.ClipboardUnavailable;
            }

            if (!target.IsInForeground)
            {
                return ReplaceStatus.SelectionChanged;
            }

            KeyboardInput.Press(VIRTUAL_KEY.VK_CONTROL, VIRTUAL_KEY.VK_V);
            return await WaitForPasteAsync(readByTarget.Task).ConfigureAwait(false) ? ReplaceStatus.Success : ReplaceStatus.NotAccepted;
        }
        finally
        {
            await RestoreAsync(snapshot).ConfigureAwait(false);
            messages.ClipboardTextRequested -= OnTextRequested;
        }

        void OnTextRequested()
        {
            var reader = TargetWindow.ProcessIdOf(PInvoke.GetOpenClipboardWindow());
            ClipboardSnapshot.ProvideText(text);
            readByTarget.TrySetResult(reader is 0 || reader == TargetWindow.ProcessIdOf(target.Handle));
        }
    }

    private static async Task<bool> WaitForPasteAsync(Task<bool> readByTarget)
    {
        try
        {
            var isTarget = await readByTarget.WaitAsync(PasteTimeout).ConfigureAwait(false);
            await Task.Delay(isTarget ? SettleTime : PasteTimeout).ConfigureAwait(false);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private async Task RestoreAsync(ClipboardSnapshot snapshot)
    {
        var (restored, complete) = await clipboard.UseAsync(() => !clipboard.IsOwned || snapshot.Restore()).ConfigureAwait(false);
        if (!restored || !complete)
        {
            logger.LogWarning("The previous clipboard contents could not be fully restored");
        }
    }
}
