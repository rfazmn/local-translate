using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Models;

public sealed partial class HuggingFaceHub(HttpClient http, AppPaths paths, IModelFolderReader reader, ILogger<HuggingFaceHub> logger) : IModelHub
{
    private const string Api = "https://huggingface.co/api/models/";
    private const string Converter = "Xenova";
    private const string FolderPrefix = "hub-";
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan DownloadLifetime = TimeSpan.FromDays(7);

    internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);

    public async Task<HubModel> FindAsync(string nameOrLink, CancellationToken cancellationToken)
    {
        var match = Repository().Match(nameOrLink.Trim());
        if (!match.Success)
        {
            throw new ModelImportException(Texts.Get("Enter a name such as Xenova/opus-mt-en-sv, or a link to a model on huggingface.co."));
        }

        var name = match.Groups["name"].Value;
        var asked = match.Groups["owner"].Success ? $"{match.Groups["owner"].Value}/{name}" : $"{Converter}/{name}";
        ModelImportException? problem = null;
        foreach (var repository in new[] { asked, $"{Converter}/{name}" }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (await GetAsync(repository, cancellationToken).ConfigureAwait(false) is not { } info)
            {
                continue;
            }

            try
            {
                return await DescribeAsync(info, cancellationToken).ConfigureAwait(false);
            }
            catch (ModelImportException e)
            {
                problem ??= e;
            }
        }

        throw problem ?? new ModelImportException(Texts.Get("huggingface.co has no public model named {0}.", asked));
    }

    public async Task<string> DownloadAsync(HubModel model, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        DeleteOldDownloads();
        var folder = FolderOf(model);
        Directory.CreateDirectory(folder);
        var done = model.Files.Sum(f => FileDownloader.GetDownloadedSize(FileDownloader.GetLocalPath(folder, f.Path)));
        DiskSpace.Ensure(paths, 3 * model.TotalSize - done);

        var meter = new ProgressMeter(progress, model.TotalSize, done);
        var downloader = new FileDownloader(http, logger) { RetryDelay = RetryDelay };
        foreach (var file in model.Files)
        {
            var path = FileDownloader.GetLocalPath(folder, file.Path);
            if (!File.Exists(path))
            {
                await downloader.DownloadAsync(model.DownloadUrl(file), file.Path, file.Size, path, meter, cancellationToken).ConfigureAwait(false);
            }
        }

        foreach (var file in model.Files)
        {
            progress?.Report(new InstallProgress(InstallStage.Verifying, model.TotalSize, model.TotalSize, 0));
            await VerifyAsync(FileDownloader.GetLocalPath(folder, file.Path), file, cancellationToken).ConfigureAwait(false);
        }

        logger.LogInformation("Downloaded {Repository} at revision {Revision}", model.Repository, model.Revision);
        return folder;
    }

    public void Discard(HubModel model) => Delete(TopFolderOf(model));

    private string TopFolderOf(HubModel model) => Path.Combine(paths.Cache, FolderPrefix + model.Repository.Replace("/", "--", StringComparison.Ordinal));

    private string FolderOf(HubModel model) => Path.Combine(TopFolderOf(model), model.Revision, model.Repository.Split('/')[1]);

    private async Task<HubModel> DescribeAsync(JsonObject info, CancellationToken cancellationToken)
    {
        if (info["gated"] is JsonValue gated && (!gated.TryGetValue<bool>(out var isGated) || isGated))
        {
            throw new ModelImportException(Texts.Get("This model needs an account on huggingface.co. Download it there and use “Add from disk”."));
        }

        var files = (info["siblings"]?.AsArray() ?? [])
            .Select(f => new HubFile((string)f!["rfilename"]!, (long?)f["size"] ?? 0, (string?)f["lfs"]?["sha256"], (string?)f["blobId"] ?? ""))
            .ToDictionary(f => f.Path);
        var id = (string)info["id"]!;
        var chosen = reader.ChooseFiles(id, files.Keys).Select(path => files[path]).ToArray();
        var license = ReadLicense(info) ?? await ReadOriginalLicenseAsync(info, cancellationToken).ConfigureAwait(false);
        return new HubModel(id, (string)info["sha"]!, license, chosen);
    }

    private async Task<string?> ReadOriginalLicenseAsync(JsonObject info, CancellationToken cancellationToken)
    {
        var original = First(info["cardData"]?["base_model"]);
        return original is not null && Repository().IsMatch(original) && await GetAsync(original, cancellationToken).ConfigureAwait(false) is { } card
            ? ReadLicense(card)
            : null;
    }

    private static string? ReadLicense(JsonObject info) => First(info["cardData"]?["license"]);

    private static string? First(JsonNode? value) => value switch
    {
        JsonArray { Count: > 0 } list => First(list[0]),
        JsonValue text when text.TryGetValue<string>(out var result) => result,
        _ => null,
    };

    private async Task<JsonObject?> GetAsync(string repository, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(AnswerTimeout);
        try
        {
            using var response = await http.GetAsync(new Uri($"{Api}{repository}?blobs=true"), timeout.Token).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync(InfrastructureJsonContext.Default.JsonObject, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ModelImportException(Texts.Get("huggingface.co could not be reached. Check your internet connection and try again."), e);
        }
    }

    private static async Task VerifyAsync(string path, HubFile file, CancellationToken cancellationToken)
    {
        if (file.Sha256 is { } sha256)
        {
            await FileDownloader.VerifyAsync(path, file.Path, sha256, cancellationToken).ConfigureAwait(false);
        }
        else if (GitHashOf(await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false)) != file.GitHash)
        {
            FileDownloader.Reject(path, file.Path);
        }
    }

    internal static string GitHashOf(byte[] content)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(Encoding.ASCII.GetBytes($"blob {content.Length}\0"));
        hash.AppendData(content);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private void DeleteOldDownloads()
    {
        if (!Directory.Exists(paths.Cache))
        {
            return;
        }

        foreach (var folder in Directory.GetDirectories(paths.Cache, FolderPrefix + "*"))
        {
            if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(folder) > DownloadLifetime)
            {
                Delete(folder);
            }
        }
    }

    private void Delete(string folder) => Folders.TryDelete(folder, logger);

    [GeneratedRegex(@"^(?:(?:https?://)?(?:www\.)?(?:huggingface\.co|hf\.co)/)?(?:(?<owner>[\w][\w.-]*)/)?(?<name>[\w][\w.-]*)(?:/(?:tree|blob|resolve)/.*)?/?(?:\?.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Repository();
}
