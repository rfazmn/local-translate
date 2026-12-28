using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed class ModelItemViewModel(CatalogModel model, VoiceItemViewModel? voice, AppServices services)
    : DownloadItemViewModel(model, services.Installed, services.Installer, services.Loggers.CreateLogger<ModelItemViewModel>())
{
    public LanguagePair Pair { get; } = model.Pair;
    public string Languages { get; } = TranslationResult.Describe(model.Pair);
    public string ForeignLanguage { get; } = Language.Get(model.SourceLanguage == "en" ? model.TargetLanguage : model.SourceLanguage).ToString();
    public VoiceItemViewModel? Voice => voice;

    public override string ConsentText { get; } = Texts.Get(
        "This downloads {0} from huggingface.co and uses about {1} of disk space. The model is by {2} and licensed under {3}.",
        FormatSize(model.TotalSize), FormatSize(2 * model.TotalSize), model.Author, model.License);

    public override string RemovalText => IsImported
        ? Texts.Get("Remove this model? The folder you added it from is not changed.")
        : Texts.Get("Remove this model? You need internet access to download it again.");

    public override string RemoveLabel => Texts.Get("Remove model");

    protected override Task UnloadAsync() => services.Translator.UnloadAsync();
}
