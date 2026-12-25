using System.ComponentModel;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LocalTranslate.Platform.Windows.Screen;

public sealed class ScreenCapture : IScreenCapture
{
    private const int BytesPerPixel = 4;

    public unsafe ScreenImage CaptureAll()
    {
        var area = new ScreenRect(
            PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_XVIRTUALSCREEN),
            PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_YVIRTUALSCREEN),
            PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXVIRTUALSCREEN),
            PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYVIRTUALSCREEN));
        var screen = PInvoke.GetDC(HWND.Null);
        var memory = PInvoke.CreateCompatibleDC(screen);
        var bitmap = PInvoke.CreateCompatibleBitmap(screen, area.Width, area.Height);
        try
        {
            var previous = PInvoke.SelectObject(memory, (HGDIOBJ)bitmap);
            var isCopied = PInvoke.BitBlt(memory, 0, 0, area.Width, area.Height, screen, area.X, area.Y, ROP_CODE.SRCCOPY | ROP_CODE.CAPTUREBLT);
            PInvoke.SelectObject(memory, previous);
            var info = new BITMAPINFO
            {
                bmiHeader = new BITMAPINFOHEADER
                {
                    biSize = (uint)sizeof(BITMAPINFOHEADER),
                    biWidth = area.Width,
                    biHeight = -area.Height,
                    biPlanes = 1,
                    biBitCount = BytesPerPixel * 8,
                },
            };
            var pixels = new byte[area.Width * area.Height * BytesPerPixel];
            fixed (byte* target = pixels)
            {
                if (!isCopied || PInvoke.GetDIBits(memory, bitmap, 0, (uint)area.Height, target, &info, DIB_USAGE.DIB_RGB_COLORS) == 0)
                {
                    throw new Win32Exception();
                }
            }

            for (var i = BytesPerPixel - 1; i < pixels.Length; i += BytesPerPixel)
            {
                pixels[i] = byte.MaxValue;
            }

            return new ScreenImage(area, pixels);
        }
        finally
        {
            PInvoke.DeleteObject((HGDIOBJ)bitmap);
            PInvoke.DeleteDC(memory);
            _ = PInvoke.ReleaseDC(HWND.Null, screen);
        }
    }
}
