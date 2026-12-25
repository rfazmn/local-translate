using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Selection;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace LocalTranslate.Platform.Windows.Shell;

public sealed class PopupDismissal : IPopupDismissal
{
    public IDisposable Watch(Func<ScreenRect> getBounds, Action onDismiss) => new DismissWatcher(getBounds, onDismiss);

    private sealed class DismissWatcher : IDisposable
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(40);
        private readonly Func<ScreenRect> _getBounds;
        private readonly Action _onDismiss;
        private readonly Timer _timer;
        private int _finished;

        public DismissWatcher(Func<ScreenRect> getBounds, Action onDismiss)
        {
            _getBounds = getBounds;
            _onDismiss = onDismiss;
            WasPressed(VIRTUAL_KEY.VK_ESCAPE);
            WasPressed(VIRTUAL_KEY.VK_LBUTTON);
            WasPressed(VIRTUAL_KEY.VK_RBUTTON);
            _timer = new Timer(state => Check(), null, Interval, Interval);
        }

        private void Check()
        {
            var clicked = WasPressed(VIRTUAL_KEY.VK_LBUTTON) | WasPressed(VIRTUAL_KEY.VK_RBUTTON);
            var clickedOutside = clicked && PInvoke.GetCursorPos(out var point) && !_getBounds().Contains(point.X, point.Y);
            if (!clickedOutside && !WasPressed(VIRTUAL_KEY.VK_ESCAPE))
            {
                return;
            }

            if (Interlocked.Exchange(ref _finished, 1) == 0)
            {
                _onDismiss();
            }
        }

        private static bool WasPressed(VIRTUAL_KEY key) => (PInvoke.GetAsyncKeyState((int)key) & 0x8001) != 0;

        public void Dispose()
        {
            Interlocked.Exchange(ref _finished, 1);
            _timer.Dispose();
        }
    }
}
