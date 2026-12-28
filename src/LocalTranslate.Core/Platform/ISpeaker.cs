namespace LocalTranslate.Core.Platform;

public interface ISpeaker
{
    event EventHandler? VoicesChanged;

    bool CanSpeak(string language);

    Task SpeakAsync(string text, string language, CancellationToken cancellationToken);
}
