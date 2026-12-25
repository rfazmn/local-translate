using System.Text.Json;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Words;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Storage;

public sealed class WordListStore : IWordList
{
    private readonly string _path;
    private readonly ILogger<WordListStore> _logger;
    private bool _needsCopy;

    public WordListStore(AppPaths paths, ILogger<WordListStore> logger)
    {
        _path = paths.WordsFile;
        _logger = logger;
        Entries = Load();
    }

    public event EventHandler? Changed;

    public IReadOnlyList<WordEntry> Entries { get; private set; }

    public void Save(IReadOnlyList<WordEntry> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        _needsCopy = _needsCopy && !ConfigFile.TryKeepDamagedCopy(_path, _logger);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize([.. entries], InfrastructureJsonContext.Default.WordEntryArray));
        File.Move(temporary, _path, overwrite: true);
        Entries = [.. entries];
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private WordEntry[] Load()
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        try
        {
            var loaded = JsonSerializer.Deserialize(ConfigFile.Read(_path), InfrastructureJsonContext.Default.WordEntryArray) ?? [];
            return [.. loaded.Where(IsUsable)];
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("The word list could not be read ({Error})", e.GetType().Name);
            _needsCopy = !ConfigFile.TryKeepDamagedCopy(_path, _logger);
            return [];
        }
    }

    private static bool IsUsable(WordEntry? entry) =>
        entry is not null
        && Language.IsKnown(entry.FirstLanguage ?? "")
        && Language.IsKnown(entry.SecondLanguage ?? "")
        && !string.IsNullOrWhiteSpace(entry.First)
        && !string.IsNullOrWhiteSpace(entry.Second);
}
