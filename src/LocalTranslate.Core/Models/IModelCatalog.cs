namespace LocalTranslate.Core.Models;

public interface IModelCatalog
{
    IReadOnlyList<CatalogModel> Models { get; }
    IReadOnlyList<CatalogModel> Voices { get; }
}
