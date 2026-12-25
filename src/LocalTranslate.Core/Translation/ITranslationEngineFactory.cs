using LocalTranslate.Core.Models;

namespace LocalTranslate.Core.Translation;

public interface ITranslationEngineFactory
{
    string Backend { get; }

    ITranslationEngine Create(InstalledModel model);
}
