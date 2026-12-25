namespace LocalTranslate.Core.Platform;

public sealed class SingleVoiceSpeaker(ISpeaker speaker) : ISpeaker
{
    private readonly Lock _lock = new();
    private CancellationTokenSource? _current;

    public bool CanSpeak(string language) => speaker.CanSpeak(language);

    public async Task SpeakAsync(string text, string language, CancellationToken cancellationToken)
    {
        using var turn = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (_lock)
        {
            _current?.Cancel();
            _current = turn;
        }

        try
        {
            await speaker.SpeakAsync(text, language, turn.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_lock)
            {
                if (_current == turn)
                {
                    _current = null;
                }
            }
        }
    }
}
