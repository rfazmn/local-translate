using System.Text.Json;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Storage;

namespace LocalTranslate.Infrastructure.Models;

public sealed class EmbeddedModelCatalog : IModelCatalog
{
    public EmbeddedModelCatalog()
    {
        using var stream = typeof(EmbeddedModelCatalog).Assembly.GetManifestResourceStream("catalog.models.json")
            ?? throw new InvalidOperationException("The model catalog is missing from the build.");
        (Models, Voices) = JsonSerializer.Deserialize(stream, InfrastructureJsonContext.Default.CatalogDocument)!;
    }

    public IReadOnlyList<CatalogModel> Models { get; }
    public IReadOnlyList<CatalogModel> Voices { get; }
}
