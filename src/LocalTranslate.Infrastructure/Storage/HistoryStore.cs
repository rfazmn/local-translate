using System.Text.Json;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Storage;

public sealed class HistoryStore(AppPaths paths, ILogger<HistoryStore> logger) : IHistory, IDisposable
{
    public const int MaxEntries = 1000;
    public const int MaxCharacters = 1_000_000;

    private static readonly TimeSpan LastSave = TimeSpan.FromSeconds(5);

    private readonly string _path = paths.HistoryFile;
    private List<HistoryEntry>? _entries;
    private Task _saving = Task.CompletedTask;
    private bool _needsCopy;

    public event EventHandler? Changed;

    public IReadOnlyList<HistoryEntry> Entries => _entries ??= Load();

    private string TemporaryPath => _path + ".tmp";
    private string DamagedPath => _path + ConfigFile.DamagedSuffix;

    public void Add(HistoryEntry entry, HistoryEntry? replaced = null) => Change(entries =>
    {
        entries.RemoveAll(e => e == replaced || (e.Text == entry.Text && e.Pair == entry.Pair));
        entries.Insert(0, entry);
        var characters = 0;
        var kept = entries.TakeWhile((e, i) => i < MaxEntries && (characters += e.Text.Length + e.Translation.Length) <= MaxCharacters).Count();
        entries.RemoveRange(kept, entries.Count - kept);
    });

    public void Remove(HistoryEntry entry) => Change(entries => entries.Remove(entry));

    public void Clear() => Change(entries => entries.Clear());

    public void Dispose() => _saving.Wait(LastSave);

    private void Change(Action<List<HistoryEntry>> change)
    {
        List<HistoryEntry> entries = [.. Entries];
        change(entries);
        _entries = entries;
        _saving = _saving.ContinueWith(_ => Save(entries), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Save(List<HistoryEntry> entries)
    {
        try
        {
            if (entries.Count == 0)
            {
                Array.ForEach([_path, TemporaryPath, DamagedPath], File.Delete);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            _needsCopy = _needsCopy && !ConfigFile.TryKeepDamagedCopy(_path, logger);
            File.WriteAllText(TemporaryPath, JsonSerializer.Serialize([.. entries], InfrastructureJsonContext.Default.HistoryEntryArray));
            File.Move(TemporaryPath, _path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogError("The history could not be saved ({Error})", e.GetType().Name);
        }
    }

    private List<HistoryEntry> Load()
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        try
        {
            var loaded = JsonSerializer.Deserialize(ConfigFile.Read(_path), InfrastructureJsonContext.Default.HistoryEntryArray) ?? [];
            return [.. loaded.Where(IsUsable)];
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("The history could not be read ({Error})", e.GetType().Name);
            _needsCopy = !ConfigFile.TryKeepDamagedCopy(_path, logger);
            return [];
        }
    }

    private static bool IsUsable(HistoryEntry? entry) =>
        entry is not null
        && Language.IsKnown(entry.SourceLanguage ?? "")
        && Language.IsKnown(entry.TargetLanguage ?? "")
        && !string.IsNullOrWhiteSpace(entry.Text)
        && !string.IsNullOrWhiteSpace(entry.Translation);
}
