using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Voices;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class VoiceSpeakerTests : IDisposable
{
    private readonly FakeVoiceEngine _engine = new();
    private readonly FakeSoundPlayer _player = new();
    private readonly ManualTimeProvider _time = new();
    private readonly VoiceSpeaker _speaker;

    public VoiceSpeakerTests() => _speaker = new VoiceSpeaker(
        new FakeModels(Fake.Model("en", "en")), _player, new MemorySettings(new AppSettings()), [_engine], NullLogger<VoiceSpeaker>.Instance, _time);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _speaker.Dispose();

    [Fact]
    public void CanSpeak_OnlyInstalledVoice_IsTrueForItsLanguage()
    {
        Assert.True(_speaker.CanSpeak("en"));
        Assert.False(_speaker.CanSpeak("tr"));
    }

    [Fact]
    public async Task SpeakAsync_SeveralSentences_PlaysThemInOrder()
    {
        await _speaker.SpeakAsync("One. Three words here!\n\n– 👍\nLast one?", "en", Token);
        Assert.Equal(["One.", "Three words here!", "Last one?"], _engine.Sentences);
        Assert.Equal(_engine.Sentences.Select(s => (float)s.Length), _player.Played);
    }

    [Fact]
    public async Task SpeakAsync_NoVoiceForTheLanguage_StaysSilent()
    {
        await _speaker.SpeakAsync("Merhaba", "tr", Token);
        Assert.Empty(_player.Played);
        Assert.Equal(0, _engine.Loads);
    }

    [Fact]
    public async Task SpeakAsync_AnotherTextStarts_StopsTheFirst()
    {
        _player.IsWaiting = true;
        var first = _speaker.SpeakAsync("one", "en", Token);
        await _player.Started.Task.WaitAsync(Token);
        _player.IsWaiting = false;
        await _speaker.SpeakAsync("other", "en", Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.Equal([3f, 5f], _player.Played);
        Assert.Equal(1, _engine.Loads);
    }

    [Fact]
    public async Task UnloadAsync_WhileSpeaking_StopsAndUnloads()
    {
        _player.IsWaiting = true;
        var speaking = _speaker.SpeakAsync("one. two. three.", "en", Token);
        await _player.Started.Task.WaitAsync(Token);
        await _speaker.UnloadAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => speaking);
        Assert.False(_speaker.HasLoadedVoice);
        Assert.Equal(1, _engine.Unloads);
    }

    [Fact]
    public async Task SpeakAsync_IdleAfterwards_UnloadsTheVoice()
    {
        await _speaker.SpeakAsync("one", "en", Token);
        Assert.True(_speaker.HasLoadedVoice);
        Assert.Equal(TimeSpan.FromMinutes(new AppSettings().UnloadAfterMinutes), _time.DueTime);
        _time.Fire();
        Assert.False(_speaker.HasLoadedVoice);

        await _speaker.SpeakAsync("two", "en", Token);
        Assert.Equal(2, _engine.Loads);
    }
}
