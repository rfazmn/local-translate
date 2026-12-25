using System.Security.Cryptography;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Models;

public sealed class ModelImporter(AppPaths paths, InstalledModelStore store, IModelFolderReader reader, ILogger<ModelImporter> logger) : IModelImporter
{
    private const string DraftPrefix = "import-";
    private const int BufferSize = 1 << 20;
    private static readonly TimeSpan DraftLifetime = TimeSpan.FromDays(1);

    public ImportableModel Read(string folder) => reader.Read(folder);

    public async Task<ImportDraft> CopyAsync(ImportableModel model, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        DeleteForgottenCopies();
        var total = model.Files.Sum(f => GetLength(f.SourcePath));
        DiskSpace.Ensure(paths, 2 * total);

        var draft = new ImportDraft(model, Path.Combine(paths.Cache, $"{DraftPrefix}{Guid.NewGuid():N}"), []);
        try
        {
            var files = new List<ModelFile>();
            foreach (var file in model.Files)
            {
                files.Add(await CopyFileAsync(file, draft.Directory, files.Sum(f => f.Size), total, progress, cancellationToken).ConfigureAwait(false));
            }

            return draft with { Files = files };
        }
        catch
        {
            Discard(draft);
            throw;
        }
    }

    public InstalledModel Add(ImportDraft draft, ImportDetails details)
    {
        var model = draft.Describe(details);
        var target = Path.Combine(paths.Models, model.Info.Id);
        if (store.GetAll().Any(m => m.Info.Id == model.Info.Id))
        {
            throw new ModelImportException(
                Texts.Get("You have already added this model for {0}.", TranslationResult.Describe(details.Pair)));
        }

        if (Directory.Exists(target))
        {
            Directory.Delete(target, recursive: true);
        }

        InstalledModelStore.WriteManifest(draft.Directory, model.Manifest);
        Directory.CreateDirectory(paths.Models);
        Directory.Move(draft.Directory, target);
        store.Refresh();
        logger.LogInformation("Added {Model} from disk", model.Info.Id);
        return model with { Directory = target };
    }

    public void Discard(ImportDraft draft) => Delete(draft.Directory);

    public void DeleteForgottenCopies()
    {
        if (!Directory.Exists(paths.Cache))
        {
            return;
        }

        foreach (var folder in Directory.GetDirectories(paths.Cache, DraftPrefix + "*"))
        {
            if (DateTime.UtcNow - Directory.GetCreationTimeUtc(folder) > DraftLifetime)
            {
                Delete(folder);
            }
        }
    }

    private static async Task<ModelFile> CopyFileAsync(
        ImportFile file, string folder, long done, long total, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var path = Path.Combine(folder, file.Path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var source = new FileStream(file.SourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1, useAsync: true);
        await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, useAsync: true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        var size = 0L;
        while (await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false) is var read and > 0)
        {
            hash.AppendData(buffer, 0, read);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            size += read;
            progress?.Report(new InstallProgress(InstallStage.Copying, done + size, total, 0));
        }

        return new ModelFile(file.Path, size, Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    private static long GetLength(string path)
    {
        using var stream = File.OpenRead(path);
        return stream.Length;
    }

    private void Delete(string folder) => Folders.TryDelete(folder, logger);
}
