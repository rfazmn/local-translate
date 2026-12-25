using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Translation;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class TranslationViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(400);

    private readonly TranslationService _translator;
    private readonly HistoryRecorder _history;
    private readonly Action<LanguagePair> _openModels;
    private readonly Action<string, string, LanguagePair> _suggestWord;
    private CancellationTokenSource? _current;
    private LanguagePair? _missing;
    private LanguagePair? _shown;
    private string _shownText = "";
    private bool _isChangedByApp = true;
    private bool _isSourceChosenByUser;

    public TranslationViewModel(AppServices services, Action<LanguagePair> openModels, Action<string, string, LanguagePair> suggestWord)
    {
        _suggestWord = suggestWord;
        _translator = services.Translator;
        _history = new HistoryRecorder(services.History, services.Settings);
        _openModels = openModels;
        var logger = services.Loggers.CreateLogger<ReadAloudViewModel>();
        ReadSource = new ReadAloudViewModel(services.Speaker, logger);
        ReadTranslation = new ReadAloudViewModel(services.Speaker, logger);
        SourceOptions = [new SourceOption((Language?)null), .. Language.ByName.Select(l => new SourceOption(l))];
        TargetOptions = Language.ByName;
        Source = SourceOptions[0];
        Target = Language.Get(services.Settings.Current.HomeLanguage);
        services.Words.Changed += (_, _) => Dispatcher.UIThread.Post(() => Schedule(TimeSpan.Zero));
        services.Installed.Changed += (_, _) => Dispatcher.UIThread.Post(RetryWithNewModel);
        _isChangedByApp = false;
    }

    public ReadAloudViewModel ReadSource { get; }
    public ReadAloudViewModel ReadTranslation { get; }
    public IReadOnlyList<SourceOption> SourceOptions { get; }
    public IReadOnlyList<Language> TargetOptions { get; }

    [ObservableProperty]
    public partial SourceOption Source { get; set; }

    [ObservableProperty]
    public partial Language Target { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInput))]
    public partial string InputText { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOutput), nameof(CanRemember))]
    public partial string OutputText { get; private set; } = "";

    [ObservableProperty]
    public partial string CopyLabel { get; private set; } = Texts.Get("Copy");

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial bool NeedsModel { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMeanings))]
    public partial IReadOnlyList<MeaningItem> Meanings { get; private set; } = [];

    [ObservableProperty]
    public partial string MeaningsTitle { get; private set; } = "";

    public bool HasInput => InputText.Length > 0;
    public bool HasOutput => OutputText.Length > 0;
    public bool CanRemember => HasOutput && _shown is not null && MeaningFinder.CanLookUp(InputText);
    public bool HasMeanings => Meanings.Count > 0;

    public void UseLanguage(Language language)
    {
        if (Target == language && Source == SourceOptions[0])
        {
            return;
        }

        Change(() =>
        {
            Source = SourceOptions[0];
            Target = language;
        });
        Schedule(TimeSpan.Zero);
    }

    public void Load(string text, string translation, LanguagePair? pair)
    {
        Cancel();
        _history.StartNew();
        _shown = pair;
        Change(() =>
        {
            InputText = text;
            if (pair is { } direction)
            {
                Source = SourceOptions.First(o => o.Language?.Code == direction.Source);
                Target = Language.Get(direction.Target);
            }
        });
        _shownText = text;
        OutputText = translation;
        OfferReading();
        Status = "";
        NeedsModel = false;
        Meanings = [];
        if (translation.Length == 0)
        {
            Schedule(TimeSpan.Zero);
        }
        else if (pair is { } found)
        {
            _current = new CancellationTokenSource();
            _ = ShowMeaningsAsync(text, found, _current.Token);
        }
    }

    partial void OnInputTextChanged(string value)
    {
        ReadSource.Offer();
        Schedule(TypingPause);
    }

    partial void OnOutputTextChanged(string value)
    {
        CopyLabel = Texts.Get("Copy");
        ReadTranslation.Offer((value, Target.Code));
    }

    private void OfferReading()
    {
        if (_shown is { } pair)
        {
            ReadSource.Offer((InputText, pair.Source));
            ReadTranslation.Offer((OutputText, pair.Target));
        }
    }

    partial void OnSourceChanged(SourceOption value)
    {
        _isSourceChosenByUser = !_isChangedByApp;
        Schedule(TimeSpan.Zero);
    }

    partial void OnTargetChanged(Language value) => Schedule(TimeSpan.Zero);

    private void Schedule(TimeSpan delay)
    {
        if (_isChangedByApp)
        {
            return;
        }

        Cancel();
        if (string.IsNullOrWhiteSpace(InputText))
        {
            _history.StartNew();
            OutputText = Status = "";
            NeedsModel = false;
            Meanings = [];
            if (!_isSourceChosenByUser)
            {
                Change(() => Source = SourceOptions[0]);
            }

            return;
        }

        _current = new CancellationTokenSource();
        _ = TranslateAsync(delay, _current.Token);
    }

    private async Task TranslateAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
            var pair = await ChoosePairAsync(cancellationToken);
            Status = Texts.Get("Translating…");
            var result = await _translator.TranslateAsync(InputText, pair, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _shown = pair;
            _shownText = InputText;
            OutputText = result.Text;
            _history.Record(InputText, result.Text, pair);
            Status = Texts.Get("{0} in {1:0.0} s", result.Direction, result.Elapsed.TotalSeconds);
            NeedsModel = false;
            OnPropertyChanged(nameof(CanRemember));
            OfferReading();
            await ShowMeaningsAsync(InputText, pair, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (TranslationException e) when (!cancellationToken.IsCancellationRequested)
        {
            OutputText = "";
            Meanings = [];
            Status = e.Message;
            NeedsModel = e.Failure == TranslationFailure.ModelNotInstalled;
            _missing = e.Pair;
        }
    }

    private async Task ShowMeaningsAsync(string text, LanguagePair pair, CancellationToken cancellationToken)
    {
        try
        {
            if (!MeaningFinder.CanLookUp(text))
            {
                Meanings = [];
                return;
            }

            var meanings = await _translator.FindMeaningsAsync(text, pair, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            MeaningsTitle = Texts.Get("Meanings of “{0}”", text.Trim());
            Meanings = [.. meanings.Select(m => new MeaningItem(m, chosen => OutputText = chosen))];
        }
        catch (Exception e) when (e is OperationCanceledException or TranslationException)
        {
        }
    }

    public void ShowCopied(bool isCopied)
    {
        CopyLabel = Texts.Get(isCopied ? "Copied" : "Copy");
        if (!isCopied)
        {
            Status = Texts.Get("The clipboard is busy. Try again.");
        }
    }

    private void RetryWithNewModel()
    {
        if (NeedsModel)
        {
            Schedule(TimeSpan.Zero);
        }
    }

    private async Task<LanguagePair> ChoosePairAsync(CancellationToken cancellationToken)
    {
        if (Source.Language is { } source)
        {
            return new LanguagePair(source.Code, Target.Code);
        }

        var detected = await _translator.ResolvePairAsync(InputText, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (detected.Source == Target.Code)
        {
            Change(() => Target = Language.Get(detected.Target));
        }

        return new LanguagePair(detected.Source, Target.Code);
    }

    [RelayCommand]
    private void Swap()
    {
        var (source, target) = Source.Language is { } language
            ? (Target, language)
            : (Target, Language.Get(_shown is { } shown && HasOutput ? shown.Source : _translator.ResolvePair(InputText).Source));
        Change(() =>
        {
            Source = SourceOptions.First(o => o.Language == source);
            Target = target == source ? Language.All.First(l => l != source) : target;
            if (HasOutput && _shownText == InputText)
            {
                InputText = OutputText;
            }
        });
        Schedule(TimeSpan.Zero);
    }

    [RelayCommand]
    private void Clear() => InputText = "";

    [RelayCommand]
    private void Remember()
    {
        if (_shown is { } pair)
        {
            _suggestWord(_shownText.Trim(), OutputText, pair);
        }
    }

    [RelayCommand]
    private void OpenModels()
    {
        if (_missing is { } pair)
        {
            _openModels(pair);
        }
    }

    private void Change(Action change)
    {
        _isChangedByApp = true;
        change();
        _isChangedByApp = false;
    }

    public void Dispose()
    {
        Cancel();
        ReadSource.Dispose();
        ReadTranslation.Dispose();
    }

    private void Cancel()
    {
        _current?.Cancel();
        _current?.Dispose();
        _current = null;
    }
}
