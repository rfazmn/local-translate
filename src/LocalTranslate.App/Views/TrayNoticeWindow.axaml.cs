using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalTranslate.Core.Selection;

namespace LocalTranslate.App.Views;

public sealed partial class TrayNoticeWindow : OverlayWindow
{
    private const int EdgeGap = 16;
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(20);

    private readonly Action? _openSettings;

    public TrayNoticeWindow() => InitializeComponent();

    public TrayNoticeWindow(Action openSettings) : base(null, null)
    {
        _openSettings = openSettings;
        InitializeComponent();
    }

    public void ShowNotice()
    {
        ShowOverlay(default);
        DispatcherTimer.RunOnce(Close, Duration);
    }

    protected override (int X, int Y) Place(int width, int height, ScreenRect workArea) =>
        (workArea.X + workArea.Width - width - EdgeGap, workArea.Y + workArea.Height - height - EdgeGap);

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnOpenSettings(object? sender, RoutedEventArgs e)
    {
        Close();
        _openSettings?.Invoke();
    }
}
