using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Words;

namespace LocalTranslate.App.ViewModels;

public sealed class WordItem(WordEntry entry, Action<WordEntry> edit, Action<WordEntry> remove)
{
    public string First => entry.First;
    public string Second => entry.Second;
    public string FirstLanguage => Language.Get(entry.FirstLanguage).ToString();
    public string SecondLanguage => Language.Get(entry.SecondLanguage).ToString();
    public IRelayCommand EditCommand { get; } = new RelayCommand(() => edit(entry));
    public IRelayCommand RemoveCommand { get; } = new RelayCommand(() => remove(entry));
}
