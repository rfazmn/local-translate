using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Voices;

namespace LocalTranslate.Tests;

internal sealed class FakeSoundPlayer : ISoundPlayer
{
    public bool IsWaiting { get; set; }
    public List<float> Played { get; } = [];
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task PlayAsync(Sound sound, CancellationToken cancellationToken)
    {
        Played.Add(sound.Samples[0]);
        Started.TrySetResult();
        if (IsWaiting)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
    }
}
