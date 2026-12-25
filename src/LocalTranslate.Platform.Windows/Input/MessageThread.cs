using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LocalTranslate.Platform.Windows.Input;

public sealed class MessageThread : IDisposable
{
    private const uint InvokeMessage = PInvoke.WM_APP + 1;
    private const uint QuitMessage = PInvoke.WM_APP + 2;

    private readonly ConcurrentQueue<Action> _work = new();
    private readonly TaskCompletionSource<HWND> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread _thread;
    private readonly HWND _window;
    private WNDPROC? _windowProcedure;

    public MessageThread()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "LocalTranslate messages" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _window = _ready.Task.GetAwaiter().GetResult();
    }

    internal event Action<int>? HotkeyPressed;
    internal event Action? ClipboardTextRequested;

    internal HWND Window => _window;

    internal Task<T> InvokeAsync<T>(Func<T> function)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _work.Enqueue(() =>
        {
            try
            {
                result.SetResult(function());
            }
            catch (Exception e)
            {
                result.SetException(e);
            }
        });
        if (!PInvoke.PostMessage(_window, InvokeMessage, default, default))
        {
            result.TrySetException(new ObjectDisposedException(nameof(MessageThread)));
        }

        return result.Task;
    }

    private unsafe void Run()
    {
        try
        {
            _windowProcedure = OnMessage;
            var instance = PInvoke.GetModuleHandle((PCWSTR)null);
            fixed (char* className = $"LocalTranslate.Messages.{Guid.NewGuid():N}")
            {
                var windowClass = new WNDCLASSEXW
                {
                    cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
                    lpfnWndProc = _windowProcedure,
                    hInstance = instance,
                    lpszClassName = className,
                };
                if (PInvoke.RegisterClassEx(windowClass) == 0)
                {
                    throw new Win32Exception();
                }

                var window = PInvoke.CreateWindowEx(default, className, null, default, 0, 0, 0, 0, HWND.HWND_MESSAGE, default, instance, null);
                if (window.IsNull)
                {
                    throw new Win32Exception();
                }

                _ready.SetResult(window);
            }
        }
        catch (Exception e)
        {
            _ready.TrySetException(e);
            return;
        }

        while (PInvoke.GetMessage(out var message, HWND.Null, 0, 0).Value > 0)
        {
            PInvoke.DispatchMessage(message);
        }
    }

    private LRESULT OnMessage(HWND window, uint message, WPARAM wParam, LPARAM lParam)
    {
        switch (message)
        {
            case InvokeMessage:
                while (_work.TryDequeue(out var action))
                {
                    action();
                }

                return default;
            case PInvoke.WM_HOTKEY:
                HotkeyPressed?.Invoke((int)wParam.Value);
                return default;
            case PInvoke.WM_RENDERFORMAT:
                ClipboardTextRequested?.Invoke();
                return default;
            case QuitMessage:
                PInvoke.DestroyWindow(window);
                return default;
            case PInvoke.WM_DESTROY:
                PInvoke.PostQuitMessage(0);
                return default;
            default:
                return PInvoke.DefWindowProc(window, message, wParam, lParam);
        }
    }

    public void Dispose()
    {
        PInvoke.PostMessage(_window, QuitMessage, default, default);
        if (Thread.CurrentThread != _thread)
        {
            _thread.Join(TimeSpan.FromSeconds(2));
        }
    }
}
