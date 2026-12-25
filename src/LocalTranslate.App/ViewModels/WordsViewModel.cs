using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Words;

namespace LocalTranslate.App.ViewModels;

public sealed partial class WordsViewModel : ObservableObject
{
    private readonly AppServices _services;
    private WordEntry? _edited;

    public WordsViewModel(AppServices services)
    {
        _services = services;
        var settings = services.Settings.Current;
        FirstLanguage = Language.Get(settings.OtherLanguage);
        SecondLanguage = Language.Get(settings.HomeLanguage);
        Refresh();
    }

    public IReadOnlyList<Language> Languages { get; } = Language.ByName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<WordItem> Items { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial Language? FirstLanguage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial Language? SecondLanguage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string First { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Second { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveLabel))]
    public partial bool IsEditing { get; private set; }

    public bool IsEmpty => Items.Count == 0;
    public string SaveLabel => IsEditing ? Texts.Get("Save") : Texts.Get("Add");

    private bool CanSave => First.Any(char.IsLetterOrDigit) && Second.Any(char.IsLetterOrDigit)
        && FirstLanguage is not null && SecondLanguage is not null && FirstLanguage != SecondLanguage;

    public void Suggest(string first, string second, LanguagePair pair)
    {
        Cancel();
        var known = _services.Words.Entries.FirstOrDefault(e =>
            e.FirstLanguage == pair.Source && e.SecondLanguage == pair.Target && e.First.Equals(first, StringComparison.OrdinalIgnoreCase));
        if (known is not null)
        {
            Edit(known);
        }

        Fill(new WordEntry(pair.Source, first, pair.Target, second));
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        var entry = new WordEntry(FirstLanguage!.Code, First.Trim(), SecondLanguage!.Code, Second.Trim());
        var others = _services.Words.Entries.Where(e => e != _edited && !IsSameWord(e, entry));
        _services.Words.Save([entry, .. others]);
        Cancel();
        Refresh();
    }

    [RelayCommand]
    private void Cancel()
    {
        _edited = null;
        IsEditing = false;
        First = Second = "";
    }

    private void Edit(WordEntry entry)
    {
        _edited = entry;
        IsEditing = true;
        Fill(entry);
    }

    private void Fill(WordEntry entry)
    {
        FirstLanguage = Language.Get(entry.FirstLanguage);
        SecondLanguage = Language.Get(entry.SecondLanguage);
        First = entry.First;
        Second = entry.Second;
    }

    private void Remove(WordEntry entry)
    {
        _services.Words.Save([.. _services.Words.Entries.Where(e => e != entry)]);
        if (_edited == entry)
        {
            Cancel();
        }

        Refresh();
    }

    private void Refresh() => Items = [.. _services.Words.Entries.Select(e => new WordItem(e, Edit, Remove))];

    private static bool IsSameWord(WordEntry first, WordEntry second) =>
        first.FirstLanguage == second.FirstLanguage
        && first.SecondLanguage == second.SecondLanguage
        && first.First.Equals(second.First, StringComparison.OrdinalIgnoreCase);
}
