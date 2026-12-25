namespace LocalTranslate.Core.Models;

public interface IModelInstaller
{
    Task<InstalledModel> InstallAsync(CatalogModel model, LicenseConsent consent, IProgress<InstallProgress>? progress, CancellationToken cancellationToken);

    long GetPartialSize(CatalogModel model);

    void DiscardPartial(CatalogModel model);
}
