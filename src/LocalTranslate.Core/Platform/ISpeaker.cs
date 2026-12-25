namespace LocalTranslate.Core.Platform;

public interface ISpeaker
{
    bool CanSpeak(string language);

    Task SpeakAsync(string text, string language, CancellationToken cancellationToken);
}
