using System.Runtime.InteropServices;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Selection;
using LocalTranslate.Platform.Windows.Selection;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LocalTranslate.Platform.Windows.Input;

public sealed class ContextMenuWatcher : IContextMenuWatcher
{
    private const int MaxCloseAttempts = 3;
    private const int ChromiumRetries = 6;
    private const int MaxFocusPolls = 15;
    private const int NextToMenuEdge = 4;
    private static readonly TimeSpan ChromiumRetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan FocusPollInterval = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan FocusReturnDelay = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan InspectionTimeout = TimeSpan.FromSeconds(1.5);

    private readonly MessageThread _messages;
    private readonly ILogger<ContextMenuWatcher> _logger;
    private readonly UiAutomationReader _uiAutomation = new();
    private readonly WINEVENTPROC _callback;
    private readonly Lock _lock = new();

    private HWINEVENTHOOK _hook;
    private OpenMenu? _candidate;
    private OpenMenu? _open;

    public ContextMenuWatcher(MessageThread messages, ILogger<ContextMenuWatcher> logger)
    {
        _messages = messages;
        _logger = logger;
        _callback = OnMenuEvent;
    }

    public event EventHandler<ContextMenuOpenedEventArgs>? Opened;
    public event EventHandler? Closed;

    public void SetEnabled(bool enabled) => _messages.InvokeAsync(() =>
    {
        if (!enabled)
        {
            Unhook();
        }
        else if (_hook.IsNull)
        {
            _hook = PInvoke.SetWinEventHook(
                PInvoke.EVENT_SYSTEM_MENUEND, PInvoke.EVENT_SYSTEM_CAPTUREEND, HMODULE.Null, _callback, 0, 0,
                PInvoke.WINEVENT_OUTOFCONTEXT | PInvoke.WINEVENT_SKIPOWNPROCESS);
            if (_hook.IsNull)
            {
                _logger.LogWarning("Windows did not allow listening for menus");
            }
        }

        return true;
    }).GetAwaiter().GetResult();

    public Task CloseMenuAsync() => Task.Run(async () =>
    {
        OpenMenu? menu;
        lock (_lock)
        {
            menu = _open;
        }

        for (var attempt = 0; attempt < MaxCloseAttempts && menu is not null && IsStillOpen(menu); attempt++)
        {
            KeyboardInput.Press(VIRTUAL_KEY.VK_ESCAPE);
            await menu.Closed.WaitAsync(CloseTimeout).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        for (var poll = 0; poll < MaxFocusPolls && menu is not null && PInvoke.GetForegroundWindow() != menu.Target; poll++)
        {
            await Task.Delay(FocusPollInterval).ConfigureAwait(false);
        }

        await Task.Delay(FocusReturnDelay).ConfigureAwait(false);
    });

    private bool IsStillOpen(OpenMenu menu) =>
        !menu.Closed.IsCompleted
        && ThreadOf(PInvoke.GetForegroundWindow()) == menu.TargetThread
        && (menu.HasOwnWindow ? (bool)PInvoke.IsWindowVisible(menu.Window) : _uiAutomation.IsMenuFocused());

    private void OnMenuEvent(HWINEVENTHOOK hook, uint eventType, HWND window, int objectId, int childId, uint thread, uint time)
    {
        switch (eventType)
        {
            case PInvoke.EVENT_SYSTEM_MENUPOPUPSTART:
            case PInvoke.EVENT_SYSTEM_CAPTURESTART when IsWpfPopup(window):
                OnPopupStart(window, thread);
                break;
            case PInvoke.EVENT_SYSTEM_MENUPOPUPEND:
            case PInvoke.EVENT_SYSTEM_CAPTUREEND:
                OnEnd(menu => menu.Window == window);
                break;
            case PInvoke.EVENT_SYSTEM_MENUEND:
                OnEnd(menu => menu.Thread == thread);
                break;
        }
    }

    private static bool IsWpfPopup(HWND window) => window != PInvoke.GetForegroundWindow() && TargetWindow.IsWpfWindow(window);

    private void OnPopupStart(HWND window, uint thread)
    {
        if (!PInvoke.GetCursorPos(out var pointer) || KeyboardInput.IsDown(VIRTUAL_KEY.VK_LBUTTON))
        {
            return;
        }

        var menu = new OpenMenu(window, thread, PInvoke.GetForegroundWindow());
        var (focus, hasTextCursor) = FocusOf(menu.TargetThread);
        lock (_lock)
        {
            _candidate = menu;
        }

        _ = Task.Run(() => InspectAsync(menu, focus, hasTextCursor, pointer.X, pointer.Y));
    }

    private void OnEnd(Func<OpenMenu, bool> isMatch)
    {
        lock (_lock)
        {
            if (_candidate is not null && isMatch(_candidate))
            {
                _candidate = null;
            }

            if (_open is null || !isMatch(_open))
            {
                return;
            }

            _open.MarkClosed();
            _open = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task InspectAsync(OpenMenu menu, HWND focus, bool hasTextCursor, int pointerX, int pointerY)
    {
        try
        {
            var target = TargetWindow.From(menu.Target);
            if (target is null || target.IsElevated || target.IsTerminal)
            {
                return;
            }

            var inspection = await InspectOnceAsync(focus).ConfigureAwait(false);
            for (var retry = 0; retry < ChromiumRetries && target.IsChromium && !inspection.IsFocusKnown && IsCandidate(menu); retry++)
            {
                await Task.Delay(ChromiumRetryDelay).ConfigureAwait(false);
                inspection = await InspectOnceAsync(focus).ConfigureAwait(false);
            }

            var found = inspection.Menu
                ?? (menu.HasOwnWindow ? BoundsOf(menu.Window) : await FindMenuAroundAsync(pointerX, pointerY).ConfigureAwait(false));
            if (found is not { } bounds || !ContextMenuPlacement.IsOpenedAt(bounds, pointerX, pointerY))
            {
                return;
            }

            var selection = inspection.Selection;
            if (selection == SelectionPresence.Unknown && target.IsWpf)
            {
                selection = await Task.Run(() => _uiAutomation.FindSelectionNear(
                        (bounds.X - NextToMenuEdge, pointerY), (pointerX, bounds.Y - NextToMenuEdge)))
                    .WaitAsync(InspectionTimeout).ConfigureAwait(false);
            }

            if (selection == SelectionPresence.Present || (selection == SelectionPresence.Unknown && (hasTextCursor || target.IsChromium)))
            {
                Open(menu, new ContextMenuOpenedEventArgs(bounds, pointerX, pointerY));
            }
        }
        catch (TimeoutException)
        {
            _logger.LogWarning("UI Automation timed out while a menu was open");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Checking an open menu failed");
        }
    }

    private Task<MenuInspection> InspectOnceAsync(HWND focus) =>
        Task.Run(() => _uiAutomation.InspectMenu(focus)).WaitAsync(InspectionTimeout);

    private Task<ScreenRect?> FindMenuAroundAsync(int pointerX, int pointerY) => Task.Run(() =>
            _uiAutomation.FindMenuAt(pointerX + NextToMenuEdge, pointerY + NextToMenuEdge)
            ?? _uiAutomation.FindMenuAt(pointerX - NextToMenuEdge, pointerY - NextToMenuEdge))
        .WaitAsync(InspectionTimeout);

    private bool IsCandidate(OpenMenu menu)
    {
        lock (_lock)
        {
            return _candidate == menu;
        }
    }

    private void Open(OpenMenu menu, ContextMenuOpenedEventArgs args)
    {
        lock (_lock)
        {
            if (_candidate != menu)
            {
                return;
            }

            _candidate = null;
            _open = menu;
            Opened?.Invoke(this, args);
        }
    }

    private static unsafe uint ThreadOf(HWND window) => PInvoke.GetWindowThreadProcessId(window, null);

    private static (HWND Focus, bool HasTextCursor) FocusOf(uint thread)
    {
        var info = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
        return PInvoke.GetGUIThreadInfo(thread, ref info)
            ? (info.hwndFocus, !info.hwndCaret.IsNull)
            : default;
    }

    private static ScreenRect? BoundsOf(HWND window) =>
        PInvoke.GetWindowRect(window, out var bounds) ? new ScreenRect(bounds.left, bounds.top, bounds.Width, bounds.Height) : null;

    private void Unhook()
    {
        if (!_hook.IsNull)
        {
            PInvoke.UnhookWinEvent(_hook);
            _hook = default;
        }
    }

    public void Dispose() => _ = _messages.InvokeAsync(() =>
    {
        Unhook();
        return true;
    });

    private sealed class OpenMenu(HWND window, uint thread, HWND target)
    {
        private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public HWND Window => window;
        public uint Thread => thread;
        public HWND Target => target;
        public uint TargetThread { get; } = ThreadOf(target);
        public bool HasOwnWindow { get; } = PInvoke.GetAncestor(window, GET_ANCESTOR_FLAGS.GA_ROOT) != target;
        public Task Closed => _closed.Task;

        public void MarkClosed() => _closed.TrySetResult();
    }
}
