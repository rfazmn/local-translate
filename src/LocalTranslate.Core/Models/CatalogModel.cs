using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Models;

public sealed record CatalogModel
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string SourceLanguage { get; init; }
    public required string TargetLanguage { get; init; }
    public string? TargetMarker { get; init; }
    public required string Backend { get; init; }
    public required string Author { get; init; }
    public required string Description { get; init; }
    public required string Repository { get; init; }
    public required string Revision { get; init; }
    public required string OriginalRepository { get; init; }
    public required string License { get; init; }
    public required string LicenseUrl { get; init; }
    public required string Attribution { get; init; }
    public required IReadOnlyList<ModelFile> Files { get; init; }
    public bool IsImported { get; init; }

    public LanguagePair Pair => new(SourceLanguage, TargetLanguage);
    public long TotalSize => Files.Sum(f => f.Size);
    public Uri RepositoryUrl => new($"https://huggingface.co/{Repository}");
    public Uri OriginalRepositoryUrl => new($"https://huggingface.co/{OriginalRepository}");
    public Uri DownloadUrl(ModelFile file) => new($"https://huggingface.co/{Repository}/resolve/{Revision}/{file.Path}");

    public bool HasSameFiles(CatalogModel other) =>
        Revision == other.Revision && TargetMarker == other.TargetMarker && Files.SequenceEqual(other.Files);
}
