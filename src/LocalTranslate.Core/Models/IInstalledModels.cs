using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Models;

public interface IInstalledModels
{
    event EventHandler? Changed;

    IReadOnlyList<InstalledModel> GetAll();
    InstalledModel? Find(LanguagePair pair);
    void Use(string modelId);
    void Remove(string modelId);
}
