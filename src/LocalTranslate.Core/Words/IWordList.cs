namespace LocalTranslate.Core.Words;

public interface IWordList
{
    event EventHandler? Changed;

    IReadOnlyList<WordEntry> Entries { get; }

    void Save(IReadOnlyList<WordEntry> entries);
}
