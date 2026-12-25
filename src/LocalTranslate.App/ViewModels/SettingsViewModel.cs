using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly bool _isLoaded;

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        var current = services.Settings.Current;
        Languages = Language.ByName;
        HomeLanguage = Languages.FirstOrDefault(l => l.Code == current.HomeLanguage) ?? Languages[0];
        OtherLanguage = Languages.FirstOrDefault(l => l.Code == current.OtherLanguage && l != HomeLanguage) ?? Languages.First(l => l != HomeLanguage);
        AppLanguages = [new AppLanguageOption("", Texts.Get("Automatic (like Windows)")), .. Texts.Languages.Select(l => new AppLanguageOption(l.Key, l.Value))];
        AppLanguage = AppLanguages.First(l => l.Code == current.AppLanguage);
        UnloadAfterMinutes = current.UnloadAfterMinutes;
        UseClipboardFallback = current.UseClipboardFallback;
        ShowContextMenuButton = current.ShowContextMenuButton;
        StartWithWindows = services.Startup.IsEnabled;
        _isLoaded = true;
    }

    public IReadOnlyList<Language> Languages { get; }
    public IReadOnlyList<AppLanguageOption> AppLanguages { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsRestart))]
    public partial AppLanguageOption AppLanguage { get; set; }

    public bool NeedsRestart => Texts.Choose(AppLanguage.Code, CultureInfo.CurrentUICulture) != Texts.Language;

    [ObservableProperty]
    public partial Language HomeLanguage { get; set; }

    [ObservableProperty]
    public partial Language OtherLanguage { get; set; }

    [ObservableProperty]
    public partial int UnloadAfterMinutes { get; set; }

    [ObservableProperty]
    public partial bool UseClipboardFallback { get; set; }

    [ObservableProperty]
    public partial bool ShowContextMenuButton { get; set; }

    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    public string ReadableLanguages => Languages.Where(l => _services.TextRecognizer.Languages.Contains(l.Code)).ToArray() switch
    {
        [] => Texts.Get("Windows cannot read text from the screen yet. Add a language in the Windows settings to translate areas of the screen."),
        var readable => Texts.Get("In pictures, videos and games, Windows can read: {0}. To read another language well, add it in the Windows settings.", string.Join(", ", (object[])readable)),
    };

    public event EventHandler? LanguagesChanged;
    public event EventHandler? RestartRequested;

    [RelayCommand]
    private void Restart() => RestartRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private static void OpenLanguageSettings() => Process.Start(new ProcessStartInfo("ms-settings:regionlanguage") { UseShellExecute = true })?.Dispose();

    public void Activate()
    {
        if (ShowContextMenuButton)
        {
            _services.ContextMenu.SetEnabled(true);
        }
    }

    partial void OnAppLanguageChanged(AppLanguageOption value) => Save(s => s with { AppLanguage = value.Code });

    partial void OnHomeLanguageChanged(Language oldValue, Language newValue)
    {
        if (!_isLoaded || newValue is null)
            return;
        if (newValue == OtherLanguage)
            OtherLanguage = oldValue;
        SaveLanguages();
    }

    partial void OnOtherLanguageChanged(Language oldValue, Language newValue)
    {
        if (!_isLoaded || newValue is null)
            return;
        if (newValue == HomeLanguage)
            HomeLanguage = oldValue;
        SaveLanguages();
    }

    private void SaveLanguages()
    {
        Save(s => s with { HomeLanguage = HomeLanguage.Code, OtherLanguage = OtherLanguage.Code });
        LanguagesChanged?.Invoke(this, EventArgs.Empty);
    }

    partial void OnUnloadAfterMinutesChanged(int value) => Save(s => s with { UnloadAfterMinutes = Math.Clamp(value, 0, 24 * 60) });

    partial void OnUseClipboardFallbackChanged(bool value) => Save(s => s with { UseClipboardFallback = value });

    partial void OnShowContextMenuButtonChanged(bool value)
    {
        if (_isLoaded)
        {
            _services.ContextMenu.SetEnabled(value);
            Save(s => s with { ShowContextMenuButton = value });
        }
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (_isLoaded)
            _services.Startup.SetEnabled(value);
    }

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (_isLoaded)
        {
            _services.Settings.Save(change(_services.Settings.Current));
        }
    }
}
