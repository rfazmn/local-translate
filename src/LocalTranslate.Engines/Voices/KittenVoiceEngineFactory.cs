using LocalTranslate.Core.Models;
using LocalTranslate.Core.Voices;

namespace LocalTranslate.Engines.Voices;

public sealed class KittenVoiceEngineFactory : IVoiceEngineFactory
{
    public string Backend => "onnx-kitten";

    public IVoiceEngine Create(InstalledModel voice) => new KittenVoiceEngine(voice.Directory, voice.Info.TargetLanguage);
}
