namespace LocalTranslate.Core.Models;

public sealed record HubModel(string Repository, string Revision, string? License, IReadOnlyList<HubFile> Files)
{
    public long TotalSize => Files.Sum(f => f.Size);

    public Uri DownloadUrl(HubFile file) => new($"https://huggingface.co/{Repository}/resolve/{Revision}/{file.Path}");
}
