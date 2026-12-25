using System.Diagnostics;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Words;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Core.Translation;

public sealed class TranslationService : IDisposable
{
    public const int MaxTextLength = 20_000;
    private const int BridgeAlternatives = 4;
    private const int DirectionAlternatives = 6;

    private readonly IInstalledModels _models;
    private readonly ISettingsStore _settings;
    private readonly Dictionary<string, ITranslationEngineFactory> _factories;
    private readonly ILogger<TranslationService> _logger;
    private readonly IWordList? _words;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<(string ModelId, ITranslationEngine Engine)> _loaded = [];
    private Dictionary<string, string> _recentSegments = [];
    private LanguagePair _recentPair;
    private IReadOnlyList<WordEntry> _recentWords = [];
    private readonly ITimer _idleTimer;

    private bool _disposed;

    public TranslationService(
        IInstalledModels models,
        ISettingsStore settings,
        IEnumerable<ITranslationEngineFactory> factories,
        ILogger<TranslationService> logger,
        TimeProvider? timeProvider = null,
        IWordList? words = null)
    {
        _words = words;
        _models = models;
        _settings = settings;
        _factories = factories.ToDictionary(f => f.Backend);
        _logger = logger;
        _idleTimer = (timeProvider ?? TimeProvider.System).CreateTimer(_ => UnloadIfIdle(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public bool HasLoadedModel => _loaded.Count > 0;

    public LanguagePair ResolvePair(string text, bool isOwnText = false)
    {
        var (home, other) = (_settings.Current.HomeLanguage, _settings.Current.OtherLanguage);
        var detected = Detect(text) ?? (isOwnText ? home : other);
        return detected == home ? new LanguagePair(home, other) : new LanguagePair(detected, home);
    }

    public async Task<LanguagePair> ResolvePairAsync(string text, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var pair = ResolvePair(text);
        var opposite = new LanguagePair(pair.Target, pair.Source);
        if (!MeaningFinder.CanLookUp(text) || Detect(text) is not null || _models.Find(pair) is not { } forward || _models.Find(opposite) is not { } backward)
        {
            return pair;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            var engines = await GetEnginesAsync([forward, backward]).ConfigureAwait(false);
            var answers = await engines[0].GetAlternativesAsync(text, DirectionAlternatives, cancellationToken).ConfigureAwait(false);
            var oppositeAnswers = await engines[1].GetAlternativesAsync(text, DirectionAlternatives, cancellationToken).ConfigureAwait(false);
            return DirectionCheck.IsReversed(text, pair, answers, oppositeAnswers) ? opposite : pair;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogError(e, "Comparing the directions of {Pair} failed", pair);
            return pair;
        }
        finally
        {
            ArmIdleTimer();
            _gate.Release();
        }
    }

    private string? Detect(string text) =>
        LanguageDetector.Detect(text, [_settings.Current.HomeLanguage, _settings.Current.OtherLanguage, .. _models.GetAll().Select(m => m.Info.SourceLanguage)]);

    public Task<TranslationResult> TranslateAsync(string text, LanguagePair? pair, CancellationToken cancellationToken) =>
        TranslateAsync(text, pair, keepLines: false, cancellationToken);

    public async Task<TranslationResult> TranslateAsync(string text, LanguagePair? pair, bool keepLines, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new TranslationException(TranslationFailure.EmptyText, Texts.Get("There is no text to translate."));
        }

        if (text.Length > MaxTextLength)
        {
            throw new TranslationException(TranslationFailure.TextTooLong,
                Texts.Get("The text has {0:N0} characters. The limit is {1:N0}.", text.Length, MaxTextLength));
        }

        var direction = pair ?? ResolvePair(text);
        if (direction.Source == direction.Target)
        {
            throw new TranslationException(TranslationFailure.SameLanguage, Texts.Get("Source and target languages are the same."), direction);
        }

        var stopwatch = Stopwatch.StartNew();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            var engines = await GetEnginesAsync(FindRoute(direction)).ConfigureAwait(false);
            var words = _words?.Entries ?? [];
            if (_recentPair != direction || _recentWords != words)
            {
                _recentSegments.Clear();
                (_recentPair, _recentWords) = (direction, words);
            }

            var rules = WordRules.For(words, direction);

            var segments = TextSegmenter.Split(text, direction.Source, keepLines);
            var translated = new List<TextSegment>();
            foreach (var segment in segments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                translated.Add(segment with { Text = await TranslateSegmentAsync(engines, segment.Text, direction, rules, cancellationToken).ConfigureAwait(false) });
            }

            _recentSegments = segments.Select(s => s.Text).Distinct().Where(_recentSegments.ContainsKey).ToDictionary(s => s, s => _recentSegments[s]);

            _logger.LogInformation("Translated {Length} characters {Pair} in {Elapsed} ms", text.Length, direction, stopwatch.ElapsedMilliseconds);
            return new TranslationResult(TextSegmenter.Join(translated), direction, stopwatch.Elapsed, engines.Length > 1);
        }
        catch (Exception e) when (e is not (OperationCanceledException or TranslationException))
        {
            _logger.LogError(e, "Translation {Pair} failed", direction);
            throw new TranslationException(TranslationFailure.EngineFailed, Texts.Get("The translation engine failed. The log has details."), direction, e);
        }
        finally
        {
            ArmIdleTimer();
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<Meaning>> FindMeaningsAsync(string text, LanguagePair pair, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!MeaningFinder.CanLookUp(text) || pair.Source == pair.Target)
        {
            return [];
        }

        var stopwatch = Stopwatch.StartNew();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            var route = FindRoute(pair);
            var reverse = route.Length == 1 ? _models.Find(new LanguagePair(pair.Target, pair.Source)) : null;
            var engines = await GetEnginesAsync(reverse is null ? route : [.. route, reverse]).ConfigureAwait(false);
            var finder = new MeaningFinder(
                pair,
                route.Length == 1 ? engines[0].GetAlternativesAsync : (word, count, token) => ThroughEnglishAsync(engines, word, count, token),
                reverse is null ? null : engines[^1].GetAlternativesAsync);
            var meanings = await finder.FindAsync(text, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Found {Count} meanings {Pair} in {Elapsed} ms", meanings.Count, pair, stopwatch.ElapsedMilliseconds);
            return meanings;
        }
        catch (Exception e) when (e is not (OperationCanceledException or TranslationException))
        {
            _logger.LogError(e, "Finding meanings {Pair} failed", pair);
            return [];
        }
        finally
        {
            ArmIdleTimer();
            _gate.Release();
        }
    }

    private static async Task<IReadOnlyList<RankedText>> ThroughEnglishAsync(ITranslationEngine[] engines, string text, int count, CancellationToken cancellationToken)
    {
        var results = new List<RankedText>();
        foreach (var (english, first) in await engines[0].GetAlternativesAsync(text, BridgeAlternatives, cancellationToken).ConfigureAwait(false))
        {
            var answers = await engines[1].GetAlternativesAsync(english, BridgeAlternatives, cancellationToken).ConfigureAwait(false);
            results.AddRange(answers.Select(a => new RankedText(a.Text, a.Score * first)));
        }

        return [.. results.OrderByDescending(r => r.Score).Take(count)];
    }

    public async Task<string> TestAsync(InstalledModel model, string sentence, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Unload([]);
            _loaded.Add((model.Info.Id, await CreateEngineAsync(model).ConfigureAwait(false)));
            return await _loaded[0].Engine.TranslateAsync(sentence, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, "Testing {Model} failed", model.Info.Id);
            throw new TranslationException(TranslationFailure.EngineFailed, Texts.Get("The app cannot run this model. The log has details."), model.Info.Pair, e);
        }
        finally
        {
            Unload([]);
            _gate.Release();
        }
    }

    public async Task UnloadAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            Unload([]);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string> TranslateSegmentAsync(ITranslationEngine[] engines, string text, LanguagePair pair, WordRules rules, CancellationToken cancellationToken)
    {
        if (SentenceFrame.TryCreate(text, pair) is not { } frame)
        {
            return LaughterScript.Fit(text, pair);
        }

        if (_recentSegments.TryGetValue(text, out var known))
        {
            return known;
        }

        if (rules.FindWhole(frame.Words) is { } own)
        {
            return _recentSegments[text] = frame.Surround(own);
        }

        var output = await rules.TranslateAsync(frame.Input, RunAsync).ConfigureAwait(false);
        return _recentSegments[text] = rules.FixCapitals(frame.Finish(output));

        async Task<string> RunAsync(string sentence)
        {
            foreach (var engine in engines)
            {
                sentence = await engine.TranslateAsync(sentence, cancellationToken).ConfigureAwait(false);
            }

            return sentence;
        }
    }

    private InstalledModel[] FindRoute(LanguagePair pair)
    {
        if (_models.Find(pair) is { } direct)
        {
            return [direct];
        }

        var steps = pair.Steps.Select(step => (Step: step, Model: _models.Find(step))).ToArray();
        var missing = steps.Where(s => s.Model is null).Select(s => TranslationResult.Describe(s.Step)).ToArray();
        if (missing.Length == 0)
        {
            return [.. steps.Select(s => s.Model!)];
        }

        var message = pair.NeedsBridge
            ? Texts.Get("{0} goes through English. Not installed yet: {1}.", TranslationResult.Describe(pair), string.Join(", ", missing))
            : Texts.Get("The model for {0} is not installed.", missing[0]);
        throw new TranslationException(TranslationFailure.ModelNotInstalled, message, pair);
    }

    private async Task<ITranslationEngine[]> GetEnginesAsync(InstalledModel[] route)
    {
        Unload([.. route.Select(m => m.Info.Id)]);
        foreach (var model in route.Where(m => _loaded.All(l => l.ModelId != m.Info.Id)))
        {
            var stopwatch = Stopwatch.StartNew();
            _loaded.Add((model.Info.Id, await CreateEngineAsync(model).ConfigureAwait(false)));
            _logger.LogInformation("Loaded {Model} in {Elapsed} ms", model.Info.Id, stopwatch.ElapsedMilliseconds);
        }

        return [.. route.Select(m => _loaded.First(l => l.ModelId == m.Info.Id).Engine)];
    }

    private Task<ITranslationEngine> CreateEngineAsync(InstalledModel model) =>
        _factories.TryGetValue(model.Info.Backend, out var factory)
            ? Task.Run(() => factory.Create(model))
            : throw new InvalidOperationException($"No engine for backend '{model.Info.Backend}'.");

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
            Unload([]);
        }
        finally
        {
            _gate.Release();
        }
    }

    private void Unload(string[] keep)
    {
        var unused = _loaded.Where(l => !keep.Contains(l.ModelId)).ToArray();
        if (unused.Length == 0)
        {
            return;
        }

        foreach (var model in unused)
        {
            _loaded.Remove(model);
            model.Engine.Dispose();
            _logger.LogInformation("Unloaded {Model}", model.ModelId);
        }

        _recentSegments.Clear();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _idleTimer.Dispose();
        if (_gate.Wait(TimeSpan.FromSeconds(5)))
        {
            Unload([]);
            _gate.Release();
        }
    }
}
