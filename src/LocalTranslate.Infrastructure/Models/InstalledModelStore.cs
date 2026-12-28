using System.Text.Json;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Models;

public sealed class InstalledModelStore(string folder, ILogger<InstalledModelStore> logger) : IInstalledModels
{
    internal const string ManifestName = "installed.json";

    private readonly Lock _lock = new();
    private IReadOnlyList<InstalledModel>? _models;

    public InstalledModelStore(AppPaths paths, ILogger<InstalledModelStore> logger) : this(paths.Models, logger)
    {
    }

    public event EventHandler? Changed;

    internal string Folder => folder;

    public IReadOnlyList<InstalledModel> GetAll()
    {
        lock (_lock)
        {
            return _models ??= Scan();
        }
    }

    public InstalledModel? Find(LanguagePair pair) => GetAll().Where(m => m.Info.Pair == pair).MaxBy(m => m.Manifest.UsedSince);

    public void Use(string modelId)
    {
        if (GetAll().FirstOrDefault(m => m.Info.Id == modelId) is not { } model)
        {
            return;
        }

        WriteManifest(model.Directory, model.Manifest with { ChosenAt = DateTimeOffset.UtcNow });
        Refresh();
    }

    public void Remove(string modelId)
    {
        var model = GetAll().FirstOrDefault(m => m.Info.Id == modelId);
        if (model is null)
        {
            return;
        }

        File.Delete(model.FilePath(ManifestName));
        Refresh();
        Directory.Delete(model.Directory, recursive: true);
    }

    internal static void WriteManifest(string directory, InstalledModelManifest manifest)
    {
        var path = Path.Combine(directory, ManifestName);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(manifest, InfrastructureJsonContext.Default.InstalledModelManifest));
        File.Move(temporary, path, overwrite: true);
    }

    internal void Refresh()
    {
        lock (_lock)
        {
            _models = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private List<InstalledModel> Scan()
    {
        var models = new List<InstalledModel>();
        if (!Directory.Exists(folder))
        {
            return models;
        }

        foreach (var directory in Directory.EnumerateDirectories(folder))
        {
            var manifestPath = Path.Combine(directory, ManifestName);
            if (!File.Exists(manifestPath))
            {
                continue;
            }

            try
            {
                var manifest = JsonSerializer.Deserialize(File.ReadAllText(manifestPath), InfrastructureJsonContext.Default.InstalledModelManifest)!;
                var model = new InstalledModel(manifest, directory);
                if (manifest.Model.Files.All(f => new FileInfo(model.FilePath(f.Path)) is { Exists: true } file && file.Length == f.Size))
                {
                    models.Add(model);
                }
                else
                {
                    logger.LogWarning("Model {Model} is incomplete and will be ignored", manifest.Model.Id);
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(e, "Ignoring unreadable model folder {Folder}", Path.GetFileName(directory));
            }
        }

        return models;
    }
}
