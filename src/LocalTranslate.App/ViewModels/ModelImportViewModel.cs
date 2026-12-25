using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ModelImportViewModel(AppServices services) : ObservableObject, IDisposable
{
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);

    private readonly ILogger _logger = services.Loggers.CreateLogger<ModelImportViewModel>();
    private ImportableModel? _model;
    private Task<ImportDraft>? _copy;
    private HubModel? _download;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChoose))]
    public partial bool IsOpen { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChoose), nameof(CanEdit))]
    [NotifyCanExecuteChangedFor(nameof(TestCommand), nameof(AddCommand))]
    public partial bool IsWorking { get; private set; }

    [ObservableProperty]
    public partial string FolderText { get; private set; } = "";

    [ObservableProperty]
    public partial string LicenseText { get; private set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestCommand), nameof(AddCommand))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<Language> Sources { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<Language> Targets { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMarkers))]
    public partial IReadOnlyList<string> Markers { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestCommand))]
    public partial Language? Source { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestCommand))]
    public partial Language? Target { get; set; }

    [ObservableProperty]
    public partial string? Marker { get; set; }

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial string SampleText { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string ResultText { get; private set; } = "";

    [ObservableProperty]
    public partial string Warning { get; private set; } = "";

    public bool CanChoose => !IsOpen && !IsWorking;
    public bool CanEdit => !IsWorking;
    public bool HasMarkers => Markers.Count > 1;
    public bool HasResult => ResultText.Length > 0;

    private bool CanTest => !IsWorking && Name.Trim().Length > 0 && Source is not null && Target is not null && Source != Target;
    private bool CanAdd => CanTest && HasResult;
    private ImportDetails Details => new(Name.Trim(), new LanguagePair(Source!.Code, Target!.Code), Marker);

    public async Task OpenAsync(string folder, HubModel? download = null)
    {
        IsWorking = true;
        Status = Texts.Get("Reading the folder…");
        try
        {
            var model = await Task.Run(() => services.Importer.Read(folder));
            _download = download;
            Show(download is null ? model : model with { License = download.License ?? model.License });
            Status = "";
        }
        catch (Exception e) when (e is ModelImportException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "A model folder could not be read");
            Status = e.Message;
        }
        finally
        {
            IsWorking = false;
        }
    }

    public void Dispose()
    {
        TestCommand.Cancel();
        if (_copy is null)
        {
            return;
        }

        try
        {
            Task.WaitAll([_copy, services.Translator.UnloadAsync()], CloseTimeout);
        }
        catch (AggregateException)
        {
        }

        DiscardCopy();
    }

    private void Show(ImportableModel model)
    {
        var settings = services.Settings.Current;
        _model = model;
        Name = model.Name;
        FolderText = _download is null ? model.Folder : $"huggingface.co/{_download.Repository}";
        LicenseText = model.License is null ? Texts.Get("This model does not say which license it has.") : Texts.Get("License according to its author: {0}", model.License);
        Sources = model.Sources;
        Targets = [.. model.Targets.Select(t => t.Language)];
        Source = model.SuggestedSource ?? (model.Sources.Count < Language.All.Count ? Preferred(Sources, settings.OtherLanguage, settings.HomeLanguage) : null);
        Target = model.SuggestedTarget ?? (model.Targets.Count < Language.All.Count ? Preferred(Targets, settings.HomeLanguage, settings.OtherLanguage) : null);
        IsOpen = true;
    }

    private static Language? Preferred(IReadOnlyList<Language> languages, params string[] codes) =>
        codes.Select(code => languages.FirstOrDefault(l => l.Code == code)).FirstOrDefault(l => l is not null);

    partial void OnSourceChanged(Language? value) => ClearResult();

    partial void OnTargetChanged(Language? value)
    {
        Markers = _model?.Targets.FirstOrDefault(t => t.Language == value)?.Markers ?? [];
        Marker = Markers.Count > 0 ? Markers[0] : null;
        ClearResult();
    }

    partial void OnMarkerChanged(string? value) => ClearResult();

    private void ClearResult()
    {
        ResultText = SampleText = Warning = Status = "";
    }

    [RelayCommand(CanExecute = nameof(CanTest), IncludeCancelCommand = true)]
    private async Task TestAsync(CancellationToken cancellationToken)
    {
        ClearResult();
        IsWorking = true;
        Progress = 0;
        var status = "";
        var (details, source, target) = (Details, Source!, Target!);
        try
        {
            if (_copy is not { IsCompletedSuccessfully: true })
            {
                Status = Texts.Get("Copying the files…");
                var progress = new Progress<InstallProgress>(p => Progress = p.Fraction);
                _copy = Task.Run(() => services.Importer.CopyAsync(_model!, progress, cancellationToken), cancellationToken);
            }

            var draft = await _copy;
            Progress = 1;
            Status = Texts.Get("Testing the model…");
            var result = await services.Translator.TestAsync(draft.Describe(details), source.Sample, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            SampleText = source.Sample;
            ResultText = result.Length > 0 ? result : Texts.Get("(no text)");
            Warning = LanguageDetector.Detect(result, [source.Code, target.Code]) is { } detected && detected == target.Code
                ? ""
                : Texts.Get("This does not look like {0}. Check the languages before you add the model.", target);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is ModelImportException or TranslationException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "A model from disk could not be tested");
            status = e.Message;
        }
        finally
        {
            IsWorking = false;
            Status = status;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        try
        {
            var details = Details;
            services.Importer.Add(_copy!.Result, details);
            _copy = null;
            Close();
            Status = Texts.Get("Added. {0} now uses this model.", TranslationResult.Describe(details.Pair));
        }
        catch (Exception e) when (e is ModelImportException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "A model from disk could not be added");
            Status = e.Message;
        }
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        TestCommand.Cancel();
        await (TestCommand.ExecutionTask ?? Task.CompletedTask);
        Close();
    }

    private void Close()
    {
        DiscardCopy();
        if (_download is { } download)
        {
            _download = null;
            Task.Run(() => services.Hub.Discard(download));
        }

        _model = null;
        IsOpen = false;
        Source = Target = null;
        ClearResult();
    }

    private void DiscardCopy()
    {
        if (_copy is { IsCompletedSuccessfully: true })
        {
            services.Importer.Discard(_copy.Result);
        }

        _copy = null;
    }
}
