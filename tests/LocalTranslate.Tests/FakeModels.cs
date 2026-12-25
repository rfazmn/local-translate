using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;

namespace LocalTranslate.Tests;

internal sealed class FakeModels(params CatalogModel[] models) : IInstalledModels
{
    public event EventHandler? Changed { add { } remove { } }

    public IReadOnlyList<InstalledModel> GetAll() =>
        [.. models.Select(m => new InstalledModel(new InstalledModelManifest(m, LicenseConsent.For(m), DateTimeOffset.UtcNow), ""))];

    public InstalledModel? Find(LanguagePair pair) => GetAll().FirstOrDefault(m => m.Info.Pair == pair);
    public void Use(string modelId) => throw new NotSupportedException();
    public void Remove(string modelId) => throw new NotSupportedException();
}
