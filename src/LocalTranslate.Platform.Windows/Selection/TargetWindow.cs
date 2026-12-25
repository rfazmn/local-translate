using System.Diagnostics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.System.Threading;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed record TargetWindow(HWND Handle, string ClassName, string ProcessName, bool IsElevated)
{
    private static readonly TimeSpan ActivationTimeout = TimeSpan.FromMilliseconds(500);

    private static readonly HashSet<string> TerminalClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ConsoleWindowClass", "CASCADIA_HOSTING_WINDOW_CLASS", "mintty", "PuTTY", "VirtualConsoleClass", "org.wezfurlong.wezterm",
    };

    private static readonly HashSet<string> TerminalProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "WindowsTerminal", "conhost", "OpenConsole", "alacritty", "wezterm-gui", "mintty", "putty", "kitty", "ConEmu64", "Hyper", "Tabby",
    };

    private static readonly HashSet<string> EditorsWithTerminals = new(StringComparer.OrdinalIgnoreCase)
    {
        "Code", "Code - Insiders", "VSCodium", "Cursor", "Windsurf",
        "pycharm64", "idea64", "rider64", "webstorm64", "clion64", "goland64", "phpstorm64", "rubymine64", "datagrip64", "rustrover64", "studio64",
    };

    public bool IsChromium => ClassName.StartsWith("Chrome_WidgetWin", StringComparison.Ordinal);

    public bool IsWpf => IsWpfClass(ClassName);

    public bool MayHostTerminal => EditorsWithTerminals.Contains(ProcessName);

    public bool IsTerminal => TerminalClasses.Contains(ClassName) || TerminalProcesses.Contains(ProcessName);

    public long Id => ((nint)Handle).ToInt64();

    public bool IsInForeground => PInvoke.GetForegroundWindow() == Handle;

    public static async Task LeaveOwnWindowAsync(long id, CancellationToken cancellationToken)
    {
        var window = new HWND((nint)id);
        if (PInvoke.GetForegroundWindow() != window && ProcessIdOf(PInvoke.GetForegroundWindow()) == Environment.ProcessId)
        {
            PInvoke.SetForegroundWindow(window);
            await ClipboardAccess.WaitUntilAsync(() => PInvoke.GetForegroundWindow() == window, ActivationTimeout, cancellationToken).ConfigureAwait(false);
        }
    }

    public static TargetWindow? FromForeground() => From(PInvoke.GetForegroundWindow());

    public static TargetWindow? From(HWND window)
    {
        if (window.IsNull)
        {
            return null;
        }

        var processId = ProcessIdOf(window);
        return new TargetWindow(window, ClassNameOf(window), ProcessNameOf(processId), !Environment.IsPrivilegedProcess && IsProcessElevated(processId));
    }

    public static unsafe uint ProcessIdOf(HWND window)
    {
        uint processId;
        return PInvoke.GetWindowThreadProcessId(window, &processId) == 0 ? 0 : processId;
    }

    public static bool IsWpfWindow(HWND window) => IsWpfClass(ClassNameOf(window));

    private static bool IsWpfClass(string className) => className.StartsWith("HwndWrapper[", StringComparison.Ordinal);

    private static unsafe string ClassNameOf(HWND window)
    {
        Span<char> buffer = stackalloc char[256];
        fixed (char* pointer = buffer)
        {
            return new string(buffer[..PInvoke.GetClassName(window, pointer, buffer.Length)]);
        }
    }

    private static string ProcessNameOf(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return "";
        }
    }

    private static unsafe bool IsProcessElevated(uint processId)
    {
        var process = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process.IsNull)
        {
            return true;
        }

        try
        {
            HANDLE token;
            if (!PInvoke.OpenProcessToken(process, TOKEN_ACCESS_MASK.TOKEN_QUERY, &token))
            {
                return true;
            }

            try
            {
                TOKEN_ELEVATION elevation;
                uint size;
                return PInvoke.GetTokenInformation(token, TOKEN_INFORMATION_CLASS.TokenElevation, &elevation, (uint)sizeof(TOKEN_ELEVATION), &size)
                    && elevation.TokenIsElevated != 0;
            }
            finally
            {
                PInvoke.CloseHandle(token);
            }
        }
        finally
        {
            PInvoke.CloseHandle(process);
        }
    }
}
