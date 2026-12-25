using System.Security.Cryptography;
using System.Text;

namespace LocalTranslate.Core.Models;

public sealed record ImportDraft(ImportableModel Source, string Directory, IReadOnlyList<ModelFile> Files)
{
    private const string UnknownLicense = "Unknown";

    public InstalledModel Describe(ImportDetails details)
    {
        var model = new CatalogModel
        {
            Id = CreateId(details),
            Name = details.Name,
            SourceLanguage = details.Pair.Source,
            TargetLanguage = details.Pair.Target,
            TargetMarker = details.TargetMarker,
            Backend = Source.Backend,
            Author = "",
            Description = "Added by you from disk.",
            Repository = "",
            Revision = "",
            OriginalRepository = "",
            License = Source.License ?? UnknownLicense,
            LicenseUrl = "",
            Attribution = "",
            Files = Files,
            IsImported = true,
        };
        return new InstalledModel(new InstalledModelManifest(model, LicenseConsent.For(model), DateTimeOffset.UtcNow), Directory);
    }

    private string CreateId(ImportDetails details)
    {
        var content = string.Join('|', Files.Select(f => f.Sha256).Append(details.TargetMarker));
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..12];
        return $"own-{details.Pair.Source}-{details.Pair.Target}-{hash}";
    }
}
