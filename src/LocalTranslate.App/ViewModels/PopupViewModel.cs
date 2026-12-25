using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;

namespace LocalTranslate.App.ViewModels;

public sealed partial class PopupViewModel(TranslationService translator, ReadAloudViewModel readAloud, HistoryRecorder history, ISettingsStore settings) : ObservableObject
{
    private const int MeaningsShown = 3;

    private static string TranslatingText => Texts.Get("Translating…");

    private bool _keepLines;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTranslation), nameof(HasActions), nameof(CanReplace))]
    public partial string TranslatedText { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string Notice { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMeanings))]
    public partial string Meanings { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanReplace))]
    public partial bool IsReplaceable { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string Problem { get; private set; } = "";

    [ObservableProperty]
    public partial string Direction { get; private set; } = "";

    [ObservableProperty]
    public partial string BusyText { get; private set; } = TranslatingText;

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanOpen), nameof(HasActions))]
    public partial bool NeedsModel { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanOpen), nameof(CanSwap))]
    public partial string SourceText { get; private set; } = "";

    [ObservableProperty]
    public partial string CopyLabel { get; private set; } = Texts.Get("Copy");

    public ReadAloudViewModel ReadAloud => readAloud;
    public LanguagePair? Pair { get; private set; }
    public bool HasTranslation => TranslatedText.Length > 0;
    public bool HasProblem => Problem.Length > 0;
    public bool HasNotice => Notice.Length > 0;
    public bool HasMeanings => Meanings.Length > 0;
    public bool CanReplace => IsReplaceable && HasTranslation;
    public bool CanSwap => SourceText.Length > 0;
    public bool CanOpen => CanSwap && !NeedsModel;
    public bool HasActions => HasTranslation || NeedsModel;

    public event EventHandler? CloseRequested;
    public event EventHandler? OpenInAppRequested;
    public event EventHandler? ReplaceRequested;
    public event EventHandler? SwapRequested;

    public void Begin(string text, bool isReplaceable, bool keepLines)
    {
        Reset();
        history.StartNew();
        _keepLines = keepLines;
        SourceText = text;
        IsReplaceable = isReplaceable;
        IsBusy = true;
    }

    public void BeginReading()
    {
        Reset();
        BusyText = Texts.Get("Reading the text…");
        IsBusy = true;
    }

    public void ShowProblem(string message)
    {
        Reset();
        Problem = message;
    }

    public void ShowOriginal(string text, LanguagePair pair)
    {
        Pair = pair;
        Direction = TranslationResult.Describe(pair);
        TranslatedText = text;
        IsBusy = false;
        OfferReading(pair);
    }

    private void OfferReading(LanguagePair pair)
    {
        var (source, translation) = ((SourceText, pair.Source), (TranslatedText, pair.Target));
        if (pair.Target == settings.Current.HomeLanguage)
        {
            readAloud.Offer(source, translation);
        }
        else
        {
            readAloud.Offer(translation, source);
        }
    }

    public void ShowNotice(string message)
    {
        IsReplaceable = false;
        Notice = message;
    }

    public async Task TranslateAsync(LanguagePair? pair, CancellationToken cancellationToken)
    {
        IsBusy = true;
        var direction = pair ?? await translator.ResolvePairAsync(SourceText, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        Pair = direction;
        Direction = TranslationResult.Describe(direction);
        NeedsModel = false;
        Problem = "";
        Notice = "";
        Meanings = "";
        TranslatedText = "";
        readAloud.Offer();
        CopyLabel = Texts.Get("Copy");
        try
        {
            var result = await translator.TranslateAsync(SourceText, direction, _keepLines, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            TranslatedText = result.Text;
            Direction = result.Direction;
            IsBusy = false;
            history.Record(SourceText, result.Text, direction);
            OfferReading(direction);
        }
        catch (TranslationException e) when (!cancellationToken.IsCancellationRequested)
        {
            NeedsModel = e.Failure == TranslationFailure.ModelNotInstalled;
            Problem = e.Message;
            IsBusy = false;
        }
    }

    public async Task ShowMeaningsAsync(CancellationToken cancellationToken)
    {
        if (Pair is not { } pair || !HasTranslation)
        {
            return;
        }

        var meanings = await translator.FindMeaningsAsync(SourceText, pair, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var others = meanings
            .Select(m => m.Text)
            .Where(m => !m.Equals(TranslatedText.TrimEnd('.'), StringComparison.OrdinalIgnoreCase))
            .Take(MeaningsShown);
        Meanings = string.Join(", ", others) is { Length: > 0 } list ? Texts.Get("Also: {0}", list) : "";
    }

    [RelayCommand]
    private void Swap() => SwapRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void OpenInApp() => OpenInAppRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void Replace()
    {
        IsReplaceable = false;
        ReplaceRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ShowCopied(bool isCopied)
    {
        var problem = Texts.Get("The clipboard is busy. Try again.");
        CopyLabel = Texts.Get(isCopied ? "Copied" : "Copy");
        Notice = !isCopied ? problem : Notice == problem ? "" : Notice;
    }

    private void Reset()
    {
        readAloud.Offer();
        SourceText = TranslatedText = Problem = Notice = Meanings = Direction = "";
        IsReplaceable = false;
        BusyText = TranslatingText;
        CopyLabel = Texts.Get("Copy");
        Pair = null;
        NeedsModel = false;
        IsBusy = false;
    }
}
