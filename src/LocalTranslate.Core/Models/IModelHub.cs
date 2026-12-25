namespace LocalTranslate.Core.Models;

public interface IModelHub
{
    Task<HubModel> FindAsync(string nameOrLink, CancellationToken cancellationToken);

    Task<string> DownloadAsync(HubModel model, IProgress<InstallProgress>? progress, CancellationToken cancellationToken);

    void Discard(HubModel model);
}
