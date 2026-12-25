using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LocalTranslate.App.Views;
using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App;

public sealed class AreaTranslator(AppServices services, SelectionTranslator popup) : IDisposable
{
    private static readonly TimeSpan OwnWindowsDisappear = TimeSpan.FromMilliseconds(250);

    private readonly ILogger _logger = services.Loggers.CreateLogger<AreaTranslator>();
    private readonly List<AreaWindow> _windows = [];
    private ScreenImage? _image;
    private Bitmap? _bitmap;
    private bool _isStarting;

    public async Task StartAsync()
    {
        if (_isStarting || _windows.Count > 0)
        {
            Close();
            return;
        }

        _isStarting = true;
        try
        {
            popup.Close();
            await Task.Delay(OwnWindowsDisappear);
            _image = await Task.Run(services.ScreenCapture.CaptureAll);
            Show(_image);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Choosing an area of the screen failed");
            Close();
        }
        finally
        {
            _isStarting = false;
        }
    }

    private void Show(ScreenImage image)
    {
        _bitmap = ToBitmap(image);
        var area = image.Area;
        var helper = new Window();
        var screens = helper.Screens.All.ToArray();
        helper.Close();
        foreach (var screen in screens)
        {
            var part = screen.Bounds.Translate(new PixelVector(-area.X, -area.Y));
            var selector = new AreaSelector(_bitmap, part);
            var window = new AreaWindow(screen, selector);
            selector.Cancelled += (_, _) => Close();
            selector.Selected += (_, box) => Translate(new ScreenRect(area.X + box.X, area.Y + box.Y, box.Width, box.Height));
            window.Cancelled += (_, _) => Close();
            _windows.Add(window);
        }

        foreach (var window in _windows.OrderBy(w => w.Position == default))
        {
            window.Show();
        }

        _windows[^1].Activate();
    }

    private void Translate(ScreenRect box)
    {
        var image = _image?.Crop(box);
        Close();
        if (image is not null)
        {
            _ = popup.TranslateImageAsync(image);
        }
    }

    private static WriteableBitmap ToBitmap(ScreenImage image)
    {
        var bitmap = new WriteableBitmap(new PixelSize(image.Width, image.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using var target = bitmap.Lock();
        var row = image.Width * 4;
        for (var y = 0; y < image.Height; y++)
        {
            Marshal.Copy(image.Pixels, y * row, target.Address + (y * target.RowBytes), row);
        }

        return bitmap;
    }

    private void Close()
    {
        foreach (var window in _windows)
        {
            window.Close();
        }

        _windows.Clear();
        _bitmap?.Dispose();
        _bitmap = null;
        _image = null;
    }

    public void Dispose() => Close();
}
