using System.Diagnostics;
using Avalonia;
using LocalTranslate.Infrastructure.Storage;
using LocalTranslate.Platform.Windows.Shell;

namespace LocalTranslate.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        using var instance = new SingleInstance(new AppPaths().InstanceName);
        if (!instance.IsFirst)
        {
            if (!args.Contains(StartupRegistration.BackgroundArgument))
            {
                instance.SignalFirst();
            }

            return 0;
        }

        var exitCode = AppBuilder.Configure(() => new App(instance))
            .UsePlatformDetect()
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] })
            .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);
        if (App.IsRestarting)
        {
            instance.Dispose();
            Process.Start(Environment.ProcessPath!).Dispose();
        }

        return exitCode;
    }
}
