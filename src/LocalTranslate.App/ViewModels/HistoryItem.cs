using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Translation;

namespace LocalTranslate.App.ViewModels;

public sealed class HistoryItem(HistoryEntry entry, Action<HistoryEntry> open, Action<HistoryEntry> remove)
{
    public string Text => entry.Text;
    public string Translation => entry.Translation;
    public string Details => $"{TranslationResult.Describe(entry.Pair)}, {entry.Time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}";
    public IRelayCommand OpenCommand { get; } = new RelayCommand(() => open(entry));
    public IRelayCommand RemoveCommand { get; } = new RelayCommand(() => remove(entry));
}
