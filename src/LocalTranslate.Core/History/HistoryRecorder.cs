using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.Core.History;

public sealed class HistoryRecorder(IHistory history, ISettingsStore settings, TimeProvider? timeProvider = null)
{
    private HistoryEntry? _last;

    public void StartNew() => _last = null;

    public void Record(string text, string translation, LanguagePair pair)
    {
        if (!settings.Current.KeepHistory || string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(translation))
        {
            return;
        }

        var entry = new HistoryEntry((timeProvider ?? TimeProvider.System).GetUtcNow(), pair.Source, pair.Target, text.Trim(), translation.Trim());
        history.Add(entry, _last is { } last && entry.IsEditOf(last) ? last : null);
        _last = entry;
    }
}
