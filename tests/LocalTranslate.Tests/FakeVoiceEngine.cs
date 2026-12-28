using LocalTranslate.Core.Models;
using LocalTranslate.Core.Voices;

namespace LocalTranslate.Tests;

internal sealed class FakeVoiceEngine : IVoiceEngineFactory, IVoiceEngine
{
    public string Backend => "fake";
    public int Loads { get; private set; }
    public int Unloads { get; private set; }
    public List<string> Sentences { get; } = [];

    public IVoiceEngine Create(InstalledModel voice)
    {
        Loads++;
        return this;
    }

    public Sound Speak(string sentence, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Sentences.Add(sentence);
        return new Sound([sentence.Length], 24_000);
    }

    public void Dispose() => Unloads++;
}
