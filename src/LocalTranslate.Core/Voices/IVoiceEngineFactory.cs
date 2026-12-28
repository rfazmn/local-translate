using LocalTranslate.Core.Models;

namespace LocalTranslate.Core.Voices;

public interface IVoiceEngineFactory
{
    string Backend { get; }

    IVoiceEngine Create(InstalledModel voice);
}
