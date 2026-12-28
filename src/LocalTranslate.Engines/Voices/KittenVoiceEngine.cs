using System.Text.Json;
using LocalTranslate.Core.Voices;
using LocalTranslate.Engines.Onnx;
using Microsoft.ML.OnnxRuntime;

namespace LocalTranslate.Engines.Voices;

internal sealed class KittenVoiceEngine : IVoiceEngine
{
    private const int MaxPhonemes = 350;
    private const int BorderToken = 0;
    private const int EndToken = 10;
    private const double PauseSeconds = 0.15;
    private const double FadeSeconds = 0.005;

    private static readonly string[] Inputs = ["input_ids", "style", "speed"];
    private static readonly string[] Outputs = ["waveform", "durations"];
    private static readonly float[] NormalSpeed = [1];

    private readonly InferenceSession _session;
    private readonly Dictionary<string, int> _symbols;
    private readonly VoiceStyles _styles;
    private readonly IPronouncer _pronouncer;
    private readonly int _sampleRate;

    public KittenVoiceEngine(string directory, string language)
    {
        var config = KittenConfig.Load(Path.Combine(directory, KittenFiles.Config));
        if (!config.Languages.TryGetValue(language, out var files) || !config.Voices.TryGetValue(language, out var voices) || voices.Count == 0)
        {
            throw new InvalidDataException($"The voice model does not speak '{language}'.");
        }

        _sampleRate = config.SampleRate;
        _pronouncer = CreatePronouncer(directory, language);
        _styles = VoiceStyles.Load(Path.Combine(directory, files.VoicesFile), voices[0].Key);
        using (var stream = File.OpenRead(Path.Combine(directory, KittenFiles.Symbols)))
        {
            _symbols = JsonSerializer.Deserialize(stream, VoiceJsonContext.Default.DictionaryStringInt32)!;
        }

        _session = OnnxSessions.OpenVoice(Path.Combine(directory, files.ModelFile));
    }

    public Sound Speak(string sentence, CancellationToken cancellationToken)
    {
        var samples = new List<float>();
        foreach (var part in PhonemeText.Split(_pronouncer.Pronounce(sentence), MaxPhonemes))
        {
            samples.AddRange(Speak(Encode(part), cancellationToken));
            samples.AddRange(new float[(int)(PauseSeconds * _sampleRate)]);
        }

        return new Sound([.. samples], _sampleRate);
    }

    internal static IPronouncer CreatePronouncer(string directory, string language) => language switch
    {
        "en" => new EnglishPronouncer(directory),
        "de" => new GermanPronouncer(),
        "es" => new SpanishPronouncer(),
        "fi" => new FinnishPronouncer(),
        "fr" => new FrenchPronouncer(),
        "it" => new ItalianPronouncer(),
        "nl" => new DutchPronouncer(),
        "pt" => new PortuguesePronouncer(),
        "sv" => new SwedishPronouncer(),
        "tr" => new TurkishPronouncer(),
        _ => throw new InvalidDataException($"There are no pronunciation rules for '{language}'."),
    };

    private long[] Encode(string phonemes) =>
        [BorderToken, .. phonemes.Select(p => _symbols.GetValueOrDefault(p.ToString(), -1)).Where(id => id >= 0).Select(id => (long)id), EndToken, BorderToken];

    private float[] Speak(long[] tokens, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var options = OnnxSessions.CreateRunOptions();
        using var stop = cancellationToken.Register(() => options.Terminate = true);
        using var ids = OrtValue.CreateTensorValueFromMemory(tokens, [1, tokens.Length]);
        using var style = OrtValue.CreateTensorValueFromMemory(_styles.ForLength(tokens.Length), [1, _styles.Width]);
        using var speed = OrtValue.CreateTensorValueFromMemory(NormalSpeed, [1]);
        try
        {
            using var outputs = _session.Run(options, Inputs, [ids, style, speed], Outputs);
            return Trim(outputs[0].GetTensorDataAsSpan<float>(), outputs[1].GetTensorDataAsSpan<long>());
        }
        catch (OnnxRuntimeException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private float[] Trim(ReadOnlySpan<float> wave, ReadOnlySpan<long> durations)
    {
        var frames = 0L;
        foreach (var duration in durations)
        {
            frames += duration;
        }

        var samplesPerFrame = (int)Math.Max(1, wave.Length / Math.Max(1, frames));
        var start = (int)Math.Max(0, durations[0] - 1) * samplesPerFrame;
        var end = wave.Length - (int)Math.Max(0, durations[^1] - 1) * samplesPerFrame;
        var speech = (start + samplesPerFrame < end ? wave[start..end] : wave).ToArray();
        var fade = Math.Min((int)(FadeSeconds * _sampleRate), speech.Length / 8);
        for (var i = 0; i < fade; i++)
        {
            var volume = (float)i / fade;
            speech[i] *= volume;
            speech[^(i + 1)] *= volume;
        }

        return speech;
    }

    public void Dispose() => _session.Dispose();
}
