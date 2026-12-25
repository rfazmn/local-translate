namespace LocalTranslate.Core.Models;

public interface IModelImporter
{
    ImportableModel Read(string folder);

    Task<ImportDraft> CopyAsync(ImportableModel model, IProgress<InstallProgress>? progress, CancellationToken cancellationToken);

    InstalledModel Add(ImportDraft draft, ImportDetails details);

    void Discard(ImportDraft draft);

    void DeleteForgottenCopies();
}
