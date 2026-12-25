using System.Diagnostics;
using LocalTranslate.Platform.Windows.Input;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed class ClipboardAccess(MessageThread messages)
{
    private const int OpenAttempts = 20;
    private static readonly TimeSpan KeyReleaseTimeout = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(15);

    private static readonly VIRTUAL_KEY[] ModifierKeys =
        [VIRTUAL_KEY.VK_CONTROL, VIRTUAL_KEY.VK_MENU, VIRTUAL_KEY.VK_SHIFT, VIRTUAL_KEY.VK_LWIN, VIRTUAL_KEY.VK_RWIN];

    public bool IsOwned => PInvoke.GetClipboardOwner() == messages.Window;

    public static Task<bool> WaitForKeyReleaseAsync(CancellationToken cancellationToken) =>
        WaitUntilAsync(() => !ModifierKeys.Any(KeyboardInput.IsDown), KeyReleaseTimeout, cancellationToken);

    public static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            if (clock.Elapsed > timeout)
            {
                return false;
            }

            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    public async Task<(bool Opened, T? Result)> UseAsync<T>(Func<T> function)
    {
        for (var attempt = 0; attempt < OpenAttempts; attempt++)
        {
            (bool Opened, T? Result) outcome = await messages.InvokeAsync<(bool, T?)>(() =>
            {
                if (!PInvoke.OpenClipboard(messages.Window))
                {
                    return (false, default);
                }

                try
                {
                    return (true, function());
                }
                finally
                {
                    PInvoke.CloseClipboard();
                }
            }).ConfigureAwait(false);
            if (outcome.Opened)
            {
                return outcome;
            }

            await Task.Delay(PollInterval).ConfigureAwait(false);
        }

        return (false, default);
    }
}
