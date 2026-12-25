namespace LocalTranslate.Core.Models;

public sealed record InstalledModelManifest(
    CatalogModel Model, LicenseConsent Consent, DateTimeOffset InstalledAt, DateTimeOffset? ChosenAt = null)
{
    public DateTimeOffset UsedSince => ChosenAt ?? InstalledAt;
}
