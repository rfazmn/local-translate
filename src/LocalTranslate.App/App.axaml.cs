using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using LocalTranslate.App.ViewModels;
using LocalTranslate.App.Views;
using LocalTranslate.Core.Localization;
using LocalTranslate.Platform.Windows.Shell;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App;

public sealed class App(SingleInstance? instance) : Application
{
    private AppServices? _services;
    private MainViewModel? _main;
    private MainWindow? _window;
    private TrayIcon? _tray;
    private SelectionTranslator? _selectionTranslator;
    private AreaTranslator? _areaTranslator;
    private ContextMenuTranslator? _contextMenuTranslator;
    private bool _isStopping;

    public static bool IsRestarting { get; private set; }

    public App() : this(null)
    {
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && !Design.IsDesignMode)
        {
            Start(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var services = _services = new AppServices();
        var logger = services.Loggers.CreateLogger<App>();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception");
        TaskScheduler.UnobservedTaskException += (_, e) => logger.LogError(e.Exception, "Unobserved task exception");

        var main = _main = new MainViewModel(services);
        _selectionTranslator = new SelectionTranslator(services, ShowMainWindow, main);
        services.Hotkeys.Translate.Pressed += (_, _) => Dispatcher.UIThread.Post(() => _ = _selectionTranslator.TranslateAsync());
        services.Hotkeys.Replace.Pressed += (_, _) => Dispatcher.UIThread.Post(() => _ = _selectionTranslator.ReplaceAsync());
        _areaTranslator = new AreaTranslator(services, _selectionTranslator);
        services.Hotkeys.Area.Pressed += (_, _) => Dispatcher.UIThread.Post(() => _ = _areaTranslator.StartAsync());
        services.Hotkeys.ReadAloud.Pressed += (_, _) => Dispatcher.UIThread.Post(() => _ = _selectionTranslator.ReadAloudAsync());
        services.Hotkeys.Open.Pressed += (_, _) => Dispatcher.UIThread.Post(ShowMainWindow);
        _contextMenuTranslator = new ContextMenuTranslator(services, _selectionTranslator.TranslateAsync);
        main.Shortcuts.Activate();
        main.Settings.Activate();
        CreateTrayIcon(desktop, main);
        main.Settings.RestartRequested += (_, _) =>
        {
            IsRestarting = _isStopping = true;
            desktop.Shutdown();
        };

        instance?.OnSignal(() => Dispatcher.UIThread.Post(ShowMainWindow));
        desktop.ShutdownRequested += (_, _) => _isStopping = true;
        desktop.Exit += (_, _) => Stop();

        logger.LogInformation("Started version {Version}", AboutViewModel.Version);
        _ = Task.Run(services.Importer.DeleteForgottenCopies);
        var inBackground = desktop.Args?.Contains(StartupRegistration.BackgroundArgument) == true;
        if (services.Installed.GetAll().Count == 0)
        {
            main.SelectedTab = MainViewModel.ModelsTab;
        }

        if (inBackground)
        {
            ShowTrayNotice();
        }
        else
        {
            ShowMainWindow();
        }
    }

    private void CreateTrayIcon(IClassicDesktopStyleApplicationLifetime desktop, MainViewModel main)
    {
        var open = new NativeMenuItem(Texts.Get("Open Local Translate"));
        open.Click += (_, _) => ShowMainWindow();
        var area = new NativeMenuItem(Texts.Get("Translate an area of the screen"));
        area.Click += (_, _) => _ = _areaTranslator!.StartAsync();
        var settings = new NativeMenuItem(Texts.Get("Settings"));
        settings.Click += (_, _) => ShowSettings();
        var quit = new NativeMenuItem(Texts.Get("Quit"));
        quit.Click += (_, _) =>
        {
            _isStopping = true;
            desktop.Shutdown();
        };

        _tray = new TrayIcon
        {
            Icon = LoadIcon(),
            Menu = [open, area, settings, new NativeMenuItemSeparator(), quit],
        };
        _tray.Clicked += (_, _) => ShowMainWindow();
        UpdateToolTip();
        main.Shortcuts.Changed += (_, _) => UpdateToolTip();
        TrayIcon.SetIcons(this, [_tray]);

        void UpdateToolTip() => _tray.ToolTipText = main.Shortcuts.Translate.ActiveKeys is { } keys
            ? Texts.Get("Local Translate: select text and press {0}", keys)
            : Texts.Get("Local Translate: no shortcut active, see Shortcuts");
    }

    internal static WindowIcon LoadIcon() => new(AssetLoader.Open(new Uri("avares://LocalTranslate/Assets/app.ico")));

    private void ShowMainWindow()
    {
        if (_window is null)
        {
            _window = new MainWindow { DataContext = _main, Icon = LoadIcon() };
            _window.Closed += (_, _) =>
            {
                _window = null;
                ShowTrayNotice();
            };
            _window.Show();
        }

        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
        _window.FocusInput();
    }

    private void ShowSettings()
    {
        _main!.SelectedTab = MainViewModel.SettingsTab;
        ShowMainWindow();
    }

    private void ShowTrayNotice()
    {
        if (_isStopping || _services is not { } services || services.Settings.Current.IsTrayNoticeShown)
        {
            return;
        }

        services.Settings.Save(services.Settings.Current with { IsTrayNoticeShown = true });
        new TrayNoticeWindow(ShowSettings) { DataContext = _main!.Shortcuts }.ShowNotice();
    }

    private void Stop()
    {
        _tray?.Dispose();
        _contextMenuTranslator?.Dispose();
        _areaTranslator?.Dispose();
        _selectionTranslator?.Dispose();
        _main?.Dispose();
        _services?.Dispose();
    }
}
