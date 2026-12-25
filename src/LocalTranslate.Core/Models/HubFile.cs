namespace LocalTranslate.Core.Models;

public sealed record HubFile(string Path, long Size, string? Sha256, string GitHash);
