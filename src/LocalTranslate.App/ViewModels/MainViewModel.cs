using CommunityToolkit.Mvvm.ComponentModel;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    public const int TranslateTab = 0;
    public const int HistoryTab = 1;
    public const int ModelsTab = 2;
    public const int WordsTab = 3;
    public const int ShortcutsTab = 4;
    public const int SettingsTab = 5;

    public MainViewModel(AppServices services)
    {
        Settings = new SettingsViewModel(services);
        Words = new WordsViewModel(services);
        Shortcuts = new ShortcutsViewModel(services, Settings);
        Models = new ModelsViewModel(services, Settings);
        Translation = new TranslationViewModel(services, ShowModelsFor, SuggestWord);
        History = new HistoryViewModel(services, OpenEntry);
        About = new AboutViewModel(services);
        Settings.LanguagesChanged += (_, _) => Translation.UseLanguage(Settings.HomeLanguage);
    }

    [ObservableProperty]
    public partial int SelectedTab { get; set; }

    public TranslationViewModel Translation { get; }
    public HistoryViewModel History { get; }
    public ModelsViewModel Models { get; }
    public WordsViewModel Words { get; }
    public ShortcutsViewModel Shortcuts { get; }
    public SettingsViewModel Settings { get; }
    public AboutViewModel About { get; }

    public void ShowModelsFor(LanguagePair pair)
    {
        Models.Show(pair);
        SelectedTab = ModelsTab;
    }

    private void OpenEntry(HistoryEntry entry)
    {
        Translation.Load(entry.Text, entry.Translation, entry.Pair);
        SelectedTab = TranslateTab;
    }

    private void SuggestWord(string text, string translation, LanguagePair pair)
    {
        Words.Suggest(text, translation, pair);
        SelectedTab = WordsTab;
    }

    public void Dispose()
    {
        Translation.Dispose();
        Models.Dispose();
    }

    partial void OnSelectedTabChanged(int value)
    {
        if (value == HistoryTab)
        {
            History.Activate();
        }
        else
        {
            History.Deactivate();
        }

        Shortcuts.StopCapture();
        if (value == ModelsTab)
        {
            Models.Refresh();
        }
    }
}
