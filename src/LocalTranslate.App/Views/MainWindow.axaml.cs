using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LocalTranslate.App.ViewModels;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.Views;

public sealed partial class MainWindow : Window
{
    private const double CompactWidth = 720;
    private const double NarrowWidth = 900;

    private bool _isRightAltDown;
    private Key? _capturedKey;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnCaptureKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyUpEvent, OnCaptureKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        SizeChanged += (_, e) =>
        {
            Classes.Set("compact", e.NewSize.Width < CompactWidth);
            Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
        };
        Deactivated += (_, _) => StopCapture();
        Closed += (_, _) => StopCapture();
    }

    private ShortcutsViewModel? Shortcuts => (DataContext as MainViewModel)?.Shortcuts;

    public void FocusInput() => Dispatcher.UIThread.Post(() => Input.Focus(), DispatcherPriority.Loaded);

    private void OnCaptureKeyDown(object? sender, KeyEventArgs e)
    {
        _isRightAltDown |= e.Key == Key.RightAlt;
        if (Shortcuts is not { IsCapturing: true } shortcuts)
        {
            return;
        }

        e.Handled = true;
        _capturedKey = e.Key;
        if (e.Key == Key.Escape)
        {
            shortcuts.StopCapture();
        }
        else if (PressedKeys.NameOf(e.Key) is { } name)
        {
            shortcuts.Press(PressedKeys.Convert(e.KeyModifiers, _isRightAltDown), name);
        }
    }

    private void OnCaptureKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.RightAlt)
        {
            _isRightAltDown = false;
        }

        if (e.Key == Key.PrintScreen && Shortcuts is { IsCapturing: true } shortcuts)
        {
            shortcuts.Press(PressedKeys.Convert(e.KeyModifiers, _isRightAltDown), "PrintScreen");
            e.Handled = true;
        }
        else if (_capturedKey == e.Key)
        {
            _capturedKey = null;
            e.Handled = true;
        }
    }

    private void StopCapture()
    {
        _isRightAltDown = false;
        Shortcuts?.StopCapture();
    }

    private async void OnCopyTranslation(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel main && Clipboard is not null)
        {
            main.Translation.ShowCopied(await Clipboard.TryCopyAsync(main.Translation.OutputText));
        }
    }

    private async void OnCopyEntry(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: HistoryItem item } && Clipboard is not null && !await Clipboard.TryCopyAsync(item.Translation))
        {
            (DataContext as MainViewModel)?.History.ShowCopyProblem();
        }
    }

    private async void OnAddFromDisk(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Texts.Get("Choose the folder of the model") });
        if (DataContext is MainViewModel main && folders is [var folder] && folder.TryGetLocalPath() is { } path)
        {
            await main.Models.Import.OpenAsync(path);
        }
    }
}
