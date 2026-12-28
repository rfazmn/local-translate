using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ModelsViewModel : ObservableObject, IDisposable
{
    private readonly AppServices _services;
    private readonly Dictionary<string, VoiceItemViewModel> _voices;
    private readonly ModelItemViewModel[] _models;
    private LanguagePair? _requested;

    public ModelsViewModel(AppServices services, SettingsViewModel settings)
    {
        _services = services;
        Settings = settings;
        Import = new ModelImportViewModel(services);
        Download = new ModelDownloadViewModel(services, Import);
        _voices = services.Catalog.Voices.ToDictionary(v => v.TargetLanguage, v => new VoiceItemViewModel(v, services));
        _models = [.. services.Catalog.Models.Select(CreateItem)];
        services.Installed.Changed += (_, _) => Dispatcher.UIThread.Post(Refresh);
        services.InstalledVoices.Changed += (_, _) => Dispatcher.UIThread.Post(Refresh);
        settings.LanguagesChanged += (_, _) =>
        {
            _requested = null;
            Refresh();
        };
        Refresh();
    }

    public SettingsViewModel Settings { get; }
    public ModelImportViewModel Import { get; }
    public ModelDownloadViewModel Download { get; }

    [ObservableProperty]
    public partial IReadOnlyList<ModelItemViewModel> NeededModels { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<ModelItemViewModel> OtherModels { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<ModelItemViewModel> OwnModels { get; private set; } = [];

    [ObservableProperty]
    public partial string NeededText { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    public void Show(LanguagePair pair)
    {
        _requested = pair;
        Refresh();
    }

    public void Refresh()
    {
        RefreshOwnModels();
        foreach (var item in _models.Concat(OwnModels).Concat<DownloadItemViewModel>(_voices.Values))
        {
            item.Refresh();
        }

        var (first, second) = _requested is { } requested
            ? (requested.Source, requested.Target)
            : (Settings.HomeLanguage.Code, Settings.OtherLanguage.Code);
        var pair = new LanguagePair(first, second);
        LanguagePair[] directions = [pair, new LanguagePair(second, first)];
        var direct = directions.Where(d => d.NeedsBridge && _services.Installed.Find(d) is not null).ToArray();
        LanguagePair[] steps = [.. directions.Except(direct).SelectMany(d => d.Steps)];
        var needed = _models.Where(m => steps.Contains(m.Pair)).OrderBy(m => Array.IndexOf(steps, m.Pair)).ToArray();
        if (!needed.SequenceEqual(NeededModels))
        {
            NeededModels = needed;
        }

        var others = _models.Except(needed).OrderBy(m => !m.IsInstalled).ThenBy(m => m.ForeignLanguage, StringComparer.CurrentCulture).ToArray();
        if (!others.SequenceEqual(OtherModels))
        {
            OtherModels = others;
        }

        NeededText = (_requested is null ? "" : Texts.Get("Needed for your text.") + " ")
            + $"{Language.Get(first)} ↔ {Language.Get(second)}: "
            + (pair.NeedsBridge, direct.Length) switch
            {
                (false, _) => Texts.Get("one model for each direction. Download only the direction you need, or both."),
                (true, 0) => Texts.Get("there is no direct model, so the app translates through English. It needs two models for each direction."),
                (true, 1) => Texts.Get("your own model translates {0} directly. The other direction goes through English and needs two models.", TranslationResult.Describe(direct[0])),
                _ => Texts.Get("your own models translate both directions directly. You need no other models."),
            };

        var installed = _models.Count(m => m.IsInstalled);
        Summary = installed + OwnModels.Count == 0
            ? Texts.Get("No models installed yet. Choose your languages and download a model to start. After that no internet connection is needed.")
            : Texts.Get(
                OwnModels.Count > 0 ? "{0} of {1} models installed, and {2} of your own, using {3}." : "{0} of {1} models installed, using {3}.",
                installed, _models.Length, OwnModels.Count, DownloadItemViewModel.FormatSize(_services.Installed.GetAll().Sum(m => m.GetDiskSize())));
    }

    public void Dispose()
    {
        Download.Dispose();
        Import.Dispose();
    }

    private ModelItemViewModel CreateItem(CatalogModel model) => new(model, _voices.GetValueOrDefault(model.TargetLanguage), _services);

    private void RefreshOwnModels()
    {
        var own = _services.Installed.GetAll().Where(m => m.Info.IsImported).Select(m => m.Info).OrderBy(m => m.Name, StringComparer.CurrentCulture).ToArray();
        if (!own.Select(m => m.Id).SequenceEqual(OwnModels.Select(m => m.Id)))
        {
            OwnModels = [.. own.Select(m => OwnModels.FirstOrDefault(v => v.Id == m.Id) ?? CreateItem(m))];
        }
    }
}
