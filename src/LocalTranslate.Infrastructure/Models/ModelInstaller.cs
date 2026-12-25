using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Models;

public sealed class ModelInstaller(HttpClient http, AppPaths paths, InstalledModelStore store, ILogger<ModelInstaller> logger) : IModelInstaller
{
    private const string ReplacedPrefix = "old-";

    public Func<Task> BeforeReplace { get; init; } = () => Task.CompletedTask;
    internal TimeSpan StallTimeout { get; init; } = TimeSpan.FromSeconds(30);
    internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);

    public long GetPartialSize(CatalogModel model)
    {
        var staging = StagingFolder(model);
        return model.Files.Sum(f => DownloadedSize(staging, f));
    }

    public void DiscardPartial(CatalogModel model)
    {
        var folder = Path.Combine(paths.Cache, model.Id);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    public async Task<InstalledModel> InstallAsync(
        CatalogModel model, LicenseConsent consent, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        if (consent.ModelId != model.Id || consent.License != model.License)
        {
            throw new ArgumentException("The license consent is for a different model or license.", nameof(consent));
        }

        var staging = StagingFolder(model);
        Directory.CreateDirectory(staging);
        DiskSpace.Ensure(paths, 2 * model.TotalSize - GetPartialSize(model));

        var meter = new ProgressMeter(progress, model.TotalSize, GetPartialSize(model));
        foreach (var file in model.Files)
        {
            await DownloadAsync(model, file, staging, meter, cancellationToken).ConfigureAwait(false);
        }

        var verified = 0L;
        foreach (var file in model.Files)
        {
            progress?.Report(new InstallProgress(InstallStage.Verifying, verified, model.TotalSize, 0));
            await FileDownloader.VerifyAsync(LocalPath(staging, file), file.Path, file.Sha256, cancellationToken).ConfigureAwait(false);
            verified += file.Size;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var usedSince = store.GetAll().FirstOrDefault(m => m.Info.Id == model.Id)?.Manifest.UsedSince;
        var manifest = new InstalledModelManifest(model, consent, DateTimeOffset.UtcNow, usedSince);
        InstalledModelStore.WriteManifest(staging, manifest);

        var target = Path.Combine(paths.Models, model.Id);
        if (Directory.Exists(target))
        {
            await BeforeReplace().ConfigureAwait(false);
        }

        MoveIntoPlace(staging, target);
        Folders.TryDelete(Path.Combine(paths.Cache, model.Id), logger);
        store.Refresh();
        logger.LogInformation("Installed {Model} at revision {Revision}", model.Id, model.Revision);
        return new InstalledModel(manifest, target);
    }

    private async Task DownloadAsync(CatalogModel model, ModelFile file, string staging, ProgressMeter meter, CancellationToken cancellationToken)
    {
        var path = LocalPath(staging, file);
        if (File.Exists(path))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var partial = path + FileDownloader.PartialSuffix;
        if (await TryCopyInstalledAsync(model, file, partial, meter, cancellationToken).ConfigureAwait(false))
        {
            File.Move(partial, path, overwrite: true);
            return;
        }

        var downloader = new FileDownloader(http, logger) { StallTimeout = StallTimeout, RetryDelay = RetryDelay };
        await downloader.DownloadAsync(model.DownloadUrl(file), file.Path, file.Size, path, meter, cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> TryCopyInstalledAsync(CatalogModel model, ModelFile file, string partial, ProgressMeter meter, CancellationToken cancellationToken)
    {
        var installed = store.GetAll().FirstOrDefault(m => m.Info.Id == model.Id);
        if (installed is null || !installed.Info.Files.Contains(file)
            || await FileDownloader.HashAsync(installed.FilePath(file.Path), cancellationToken).ConfigureAwait(false) != file.Sha256)
        {
            return false;
        }

        var existing = File.Exists(partial) ? new FileInfo(partial).Length : 0;
        File.Copy(installed.FilePath(file.Path), partial, overwrite: true);
        meter.Add(file.Size - existing);
        return true;
    }

    private void MoveIntoPlace(string staging, string target)
    {
        Directory.CreateDirectory(paths.Models);
        string? previous = null;
        if (Directory.Exists(target))
        {
            previous = Path.Combine(paths.Cache, $"{ReplacedPrefix}{Guid.NewGuid():N}");
            Directory.Move(target, previous);
        }

        try
        {
            Directory.Move(staging, target);
        }
        catch when (previous is not null)
        {
            Directory.Move(previous, target);
            throw;
        }

        foreach (var replaced in Directory.GetDirectories(paths.Cache, ReplacedPrefix + "*"))
        {
            Folders.TryDelete(replaced, logger);
        }
    }

    private string StagingFolder(CatalogModel model) => Path.Combine(paths.Cache, model.Id, model.Revision);

    private static string LocalPath(string folder, ModelFile file) => FileDownloader.GetLocalPath(folder, file.Path);

    private static long DownloadedSize(string staging, ModelFile file) => FileDownloader.GetDownloadedSize(LocalPath(staging, file));
}
