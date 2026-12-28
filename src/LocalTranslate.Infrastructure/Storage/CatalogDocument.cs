using LocalTranslate.Core.Models;

namespace LocalTranslate.Infrastructure.Storage;

internal sealed record CatalogDocument(IReadOnlyList<CatalogModel> Models, IReadOnlyList<CatalogModel> Voices);
