namespace LocalTranslate.Core.History;

public interface IHistory
{
    event EventHandler? Changed;

    IReadOnlyList<HistoryEntry> Entries { get; }

    void Add(HistoryEntry entry, HistoryEntry? replaced = null);

    void Remove(HistoryEntry entry);

    void Clear();
}
