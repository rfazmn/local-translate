using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Translation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace LocalTranslate.Platform.Windows.Speech;

public sealed class WindowsSpeaker : ISpeaker
{
    public bool CanSpeak(string language) => FindVoice(language) is not null;

    public async Task SpeakAsync(string text, string language, CancellationToken cancellationToken)
    {
        if (FindVoice(language) is not { } voice)
        {
            return;
        }

        using var synthesizer = new SpeechSynthesizer { Voice = voice };
        using var player = new MediaPlayer { AudioCategory = MediaPlayerAudioCategory.Speech };
        player.CommandManager.IsEnabled = false;
        foreach (var sentence in TextSegmenter.Split(text, language).Select(s => s.Text).Where(s => s.Any(char.IsLetterOrDigit)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var stream = await synthesizer.SynthesizeTextToStreamAsync(sentence).AsTask(cancellationToken).ConfigureAwait(false);
            using var source = MediaSource.CreateFromStream(stream, stream.ContentType);
            await PlayAsync(player, source, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task PlayAsync(MediaPlayer player, MediaSource source, CancellationToken cancellationToken)
    {
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnEnded(MediaPlayer sender, object args) => finished.TrySetResult();
        void OnFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args) => finished.TrySetException(new InvalidOperationException($"Playing speech failed: {args.Error}"));
        player.MediaEnded += OnEnded;
        player.MediaFailed += OnFailed;
        try
        {
            player.Source = source;
            player.Play();
            await finished.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            player.MediaEnded -= OnEnded;
            player.MediaFailed -= OnFailed;
            player.Pause();
            player.Source = null;
        }
    }

    private static VoiceInformation? FindVoice(string language) =>
        SpeechSynthesizer.DefaultVoice is { } standard && IsFor(standard, language)
            ? standard
            : SpeechSynthesizer.AllVoices.FirstOrDefault(v => IsFor(v, language));

    private static bool IsFor(VoiceInformation voice, string language) => voice.Language.Split('-')[0] == language;
}
