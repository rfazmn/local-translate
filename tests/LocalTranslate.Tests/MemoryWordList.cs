using LocalTranslate.Core.Words;

namespace LocalTranslate.Tests;

internal sealed class MemoryWordList(params WordEntry[] entries) : IWordList
{
    public event EventHandler? Changed;

    public IReadOnlyList<WordEntry> Entries { get; private set; } = entries;

    public void Save(IReadOnlyList<WordEntry> entries)
    {
        Entries = entries;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
