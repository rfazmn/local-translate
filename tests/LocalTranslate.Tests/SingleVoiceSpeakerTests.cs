using LocalTranslate.Core.Platform;
using Xunit;

namespace LocalTranslate.Tests;

public class SingleVoiceSpeakerTests
{
    [Fact]
    public async Task SpeakAsync_AnotherTextStarts_StopsTheFirst()
    {
        var voice = new FakeVoice();
        var speaker = new SingleVoiceSpeaker(voice);
        var first = speaker.SpeakAsync("one", "en", TestContext.Current.CancellationToken);
        var second = speaker.SpeakAsync("two", "en", TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.False(second.IsCompleted);

        voice.Finish();
        await second;
        var third = speaker.SpeakAsync("three", "en", TestContext.Current.CancellationToken);
        voice.Finish();
        await third;
    }

    private sealed class FakeVoice : ISpeaker
    {
        private TaskCompletionSource _speaking = new();

        public bool CanSpeak(string language) => true;

        public Task SpeakAsync(string text, string language, CancellationToken cancellationToken)
        {
            _speaking = new TaskCompletionSource();
            return _speaking.Task.WaitAsync(cancellationToken);
        }

        public void Finish() => _speaking.SetResult();
    }
}
