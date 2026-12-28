using System.Diagnostics;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Core.Voices;

public sealed class VoiceSpeaker : ISpeaker, IDisposable
{
    private readonly IInstalledModels _voices;
    private readonly ISoundPlayer _player;
    private readonly ISettingsStore _settings;
    private readonly Dictionary<string, IVoiceEngineFactory> _factories;
    private readonly ILogger<VoiceSpeaker> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _lock = new();
    private readonly ITimer _idleTimer;
    private CancellationTokenSource? _current;
    private (string VoiceId, IVoiceEngine Engine)? _loaded;
    private bool _disposed;

    public VoiceSpeaker(
        IInstalledModels voices,
        ISoundPlayer player,
        ISettingsStore settings,
        IEnumerable<IVoiceEngineFactory> factories,
        ILogger<VoiceSpeaker> logger,
        TimeProvider? timeProvider = null)
    {
        _voices = voices;
        _player = player;
        _settings = settings;
        _factories = factories.ToDictionary(f => f.Backend);
        _logger = logger;
        _idleTimer = (timeProvider ?? TimeProvider.System).CreateTimer(_ => UnloadIfIdle(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public event EventHandler? VoicesChanged
    {
        add => _voices.Changed += value;
        remove => _voices.Changed -= value;
    }

    public bool HasLoadedVoice => _loaded is not null;

    public bool CanSpeak(string language) => Find(language) is not null;

    public async Task SpeakAsync(string text, string language, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var turn = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (_lock)
        {
            _current?.Cancel();
            _current = turn;
        }

        try
        {
            await _gate.WaitAsync(turn.Token).ConfigureAwait(false);
            try
            {
                _idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                if (Find(language) is { } voice)
                {
                    var engine = await GetEngineAsync(voice).ConfigureAwait(false);
                    var sentences = TextSegmenter.Split(text, language).Select(s => s.Text).Where(s => s.Any(char.IsLetterOrDigit));
                    await PlayAsync(engine, sentences, turn.Token).ConfigureAwait(false);
                }
            }
            finally
            {
                ArmIdleTimer();
                _gate.Release();
            }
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

    public async Task UnloadAsync()
    {
        lock (_lock)
        {
            _current?.Cancel();
        }

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            Unload();
        }
        finally
        {
            _gate.Release();
        }
    }

    private InstalledModel? Find(string language) => _voices.Find(LanguagePair.ForVoice(language));

    private async Task PlayAsync(IVoiceEngine engine, IEnumerable<string> sentences, CancellationToken cancellationToken)
    {
        var playing = Task.CompletedTask;
        try
        {
            foreach (var sentence in sentences)
            {
                var sound = await Task.Run(() => engine.Speak(sentence, cancellationToken), cancellationToken).ConfigureAwait(false);
                await playing.ConfigureAwait(false);
                playing = sound.Samples.Length > 0 ? _player.PlayAsync(sound, cancellationToken) : Task.CompletedTask;
            }
        }
        finally
        {
            await playing.ConfigureAwait(false);
        }
    }

    private async Task<IVoiceEngine> GetEngineAsync(InstalledModel voice)
    {
        if (_loaded is { } loaded && loaded.VoiceId == voice.Info.Id)
        {
            return loaded.Engine;
        }

        Unload();
        if (!_factories.TryGetValue(voice.Info.Backend, out var factory))
        {
            throw new InvalidOperationException($"No engine for backend '{voice.Info.Backend}'.");
        }

        var stopwatch = Stopwatch.StartNew();
        var engine = await Task.Run(() => factory.Create(voice)).ConfigureAwait(false);
        _loaded = (voice.Info.Id, engine);
        _logger.LogInformation("Loaded {Voice} in {Elapsed} ms", voice.Info.Id, stopwatch.ElapsedMilliseconds);
        return engine;
    }

    private void ArmIdleTimer()
    {
        var minutes = _settings.Current.UnloadAfterMinutes;
        if (!_disposed)
        {
            _idleTimer.Change(minutes > 0 ? TimeSpan.FromMinutes(minutes) : Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    private void UnloadIfIdle()
    {
        if (!_gate.Wait(0))
        {
            return;
        }

        try
        {
            Unload();
        }
        finally
        {
            _gate.Release();
        }
    }

    private void Unload()
    {
        if (_loaded is not { } loaded)
        {
            return;
        }

        _loaded = null;
        loaded.Engine.Dispose();
        _logger.LogInformation("Unloaded {Voice}", loaded.VoiceId);
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        lock (_lock)
        {
            _current?.Cancel();
        }

        _idleTimer.Dispose();
        if (_gate.Wait(TimeSpan.FromSeconds(5)))
        {
            Unload();
            _gate.Release();
        }
    }
}
