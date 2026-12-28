using System.Buffers.Binary;
using System.Runtime.InteropServices.WindowsRuntime;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Voices;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace LocalTranslate.Platform.Windows.Speech;

public sealed class WindowsSoundPlayer : ISoundPlayer
{
    private const string ContentType = "audio/wav";
    private const int HeaderSize = 44;
    private const int FormatSize = 16;

    public async Task PlayAsync(Sound sound, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(ToWave(sound).AsBuffer()).AsTask(cancellationToken).ConfigureAwait(false);
        stream.Seek(0);

        using var player = new MediaPlayer { AudioCategory = MediaPlayerAudioCategory.Speech };
        player.CommandManager.IsEnabled = false;
        using var source = MediaSource.CreateFromStream(stream, ContentType);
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

    public static byte[] ToWave(Sound sound)
    {
        var dataSize = sound.Samples.Length * sizeof(short);
        var wave = new byte[HeaderSize + dataSize];
        var header = wave.AsSpan(0, HeaderSize);
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], HeaderSize - 8 + dataSize);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], FormatSize);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], sound.SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], sound.SampleRate * sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 8 * sizeof(short));
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], dataSize);
        for (var i = 0; i < sound.Samples.Length; i++)
        {
            var sample = (short)Math.Clamp(sound.Samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(HeaderSize + i * sizeof(short)), sample);
        }

        return wave;
    }
}
