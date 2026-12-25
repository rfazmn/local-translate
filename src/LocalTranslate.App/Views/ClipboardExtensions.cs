using System.Runtime.InteropServices;
using Avalonia.Input.Platform;

namespace LocalTranslate.App.Views;

internal static class ClipboardExtensions
{
    public static async Task<bool> TryCopyAsync(this IClipboard clipboard, string text)
    {
        try
        {
            await clipboard.SetTextAsync(text);
            await clipboard.FlushAsync();
            return true;
        }
        catch (Exception e) when (e is TimeoutException or COMException)
        {
            return false;
        }
    }
}
