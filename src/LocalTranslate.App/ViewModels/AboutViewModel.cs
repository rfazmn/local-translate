using System.Diagnostics;
using System.Reflection;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.ViewModels;

public sealed partial class AboutViewModel(AppServices services)
{
    public static string Version { get; } =
        typeof(AboutViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "unknown";

    public string VersionText { get; } = Texts.Get("Version {0}", Version);
    public string DataFolderText => Texts.Get("Data folder: {0}", DataFolder);
    public string DataFolder => services.Paths.Root;

    [RelayCommand]
    private void OpenDataFolder()
    {
        Directory.CreateDirectory(DataFolder);
        Process.Start(new ProcessStartInfo(DataFolder) { UseShellExecute = true })?.Dispose();
    }
}
