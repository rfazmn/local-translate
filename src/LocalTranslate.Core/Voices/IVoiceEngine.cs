namespace LocalTranslate.Core.Voices;

public interface IVoiceEngine : IDisposable
{
    Sound Speak(string sentence, CancellationToken cancellationToken);
}
