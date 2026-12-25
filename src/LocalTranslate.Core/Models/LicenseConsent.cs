namespace LocalTranslate.Core.Models;

public sealed record LicenseConsent(string ModelId, string License, DateTimeOffset AcceptedAt)
{
    public static LicenseConsent For(CatalogModel model) => new(model.Id, model.License, DateTimeOffset.UtcNow);
}
