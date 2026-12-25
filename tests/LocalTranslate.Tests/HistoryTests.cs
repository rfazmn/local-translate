using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Settings;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class HistoryTests : IDisposable
{
    private static readonly LanguagePair Pair = new("en", "tr");

    private readonly TemporaryFolder _folder = new();
    private readonly MemorySettings _settings = new(new AppSettings { KeepHistory = true });

    private string FilePath => new AppPaths(_folder.Path).HistoryFile;

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Record_TurnedOff_SavesNothing()
    {
        Assert.False(new AppSettings().KeepHistory);
        using (var store = Open())
        {
            new HistoryRecorder(store, new MemorySettings(new AppSettings())).Record("Hello", "Merhaba", Pair);
            Assert.Empty(store.Entries);
        }

        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Record_WhileTyping_KeepsOnlyTheLastVersion()
    {
        using var store = Open();
        var recorder = new HistoryRecorder(store, _settings);
        foreach (var text in new[] { "Where", "Where are yuo", "Where are you", "Where are you now?", "Where are you" })
        {
            recorder.Record(text, "?" + text, Pair);
        }

        recorder.Record("Completely different", "Tamamen farklı", Pair);
        recorder.StartNew();
        recorder.Record("Completely different!", "Tamamen farklı!", Pair);
        Assert.Equal(["Completely different!", "Completely different", "Where are you"], store.Entries.Select(e => e.Text));
    }

    [Fact]
    public void Record_DirectionWasSwapped_ReplacesTheFirstGuess()
    {
        using var store = Open();
        var recorder = new HistoryRecorder(store, _settings);
        recorder.Record("dolu", "dolu", Pair);
        recorder.Record("dolu", "full", new LanguagePair("tr", "en"));
        Assert.Equal("full", Assert.Single(store.Entries).Translation);
    }

    [Fact]
    public void Entries_AfterReopening_AreTheSame()
    {
        HistoryEntry[] entries;
        using (var store = Open())
        {
            var recorder = new HistoryRecorder(store, _settings);
            recorder.Record("Good morning", "Günaydın", Pair);
            recorder.StartNew();
            recorder.Record("Good night", "İyi geceler", Pair);
            recorder.StartNew();
            recorder.Record(" Good morning ", "Günaydın", Pair);
            entries = [.. store.Entries];
        }

        using var reopened = Open();
        Assert.Equal(["Good morning", "Good night"], entries.Select(e => e.Text));
        Assert.Equal(entries, reopened.Entries);
        reopened.Remove(entries[0]);
        Assert.Equal([entries[1]], reopened.Entries);
    }

    [Fact]
    public void Clear_AfterADamagedFile_LeavesNoTextOnTheDisk()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "[{\"text\":\"secret");
        using (var store = Open())
        {
            Assert.Empty(store.Entries);
            Assert.True(File.Exists(FilePath + ".damaged"));
            new HistoryRecorder(store, _settings).Record("Hello", "Merhaba", Pair);
            store.Clear();
        }

        Assert.Empty(Directory.GetFiles(_folder.Path, "history*", SearchOption.AllDirectories));
    }

    [Fact]
    public void Add_TooMany_DropsTheOldest()
    {
        using var store = Open();
        for (var i = 0; i <= HistoryStore.MaxEntries; i++)
        {
            store.Add(Entry($"text {i}", "metin"));
        }

        Assert.Equal(HistoryStore.MaxEntries, store.Entries.Count);
        Assert.Equal("text 1", store.Entries[^1].Text);
        store.Add(Entry(new string('a', HistoryStore.MaxCharacters - 100), "b"));
        Assert.InRange(store.Entries.Count, 2, 20);
    }

    [Theory]
    [InlineData("", 3)]
    [InlineData("IŞIK", 1)]
    [InlineData("isik", 0)]
    [InlineData("istanbul", 1)]
    [InlineData("güzel light", 1)]
    [InlineData("guzel", 2)]
    [InlineData("paris", 0)]
    public void Find_Words_LooksInBothTexts(string query, int expected) => Assert.Equal(expected, HistorySearch.Find(
        [Entry("The light is beautiful", "Işık çok güzel"), Entry("İstanbul'a gidiyorum", "I'm going there"), Entry("What a nice day", "Ne güzel bir gün")], query).Count());

    private static HistoryEntry Entry(string text, string translation) => new(DateTimeOffset.UnixEpoch, "en", "tr", text, translation);

    private HistoryStore Open() => new(new AppPaths(_folder.Path), NullLogger<HistoryStore>.Instance);
}
