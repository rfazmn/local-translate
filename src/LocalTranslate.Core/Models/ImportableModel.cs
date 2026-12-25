using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Models;

public sealed record ImportableModel
{
    public required string Folder { get; init; }
    public required string Backend { get; init; }
    public required string Name { get; init; }
    public string? License { get; init; }
    public required IReadOnlyList<Language> Sources { get; init; }
    public required IReadOnlyList<ImportTarget> Targets { get; init; }
    public Language? SuggestedSource { get; init; }
    public Language? SuggestedTarget { get; init; }
    public required IReadOnlyList<ImportFile> Files { get; init; }
}
