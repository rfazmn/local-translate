using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed class VoiceItemViewModel(CatalogModel voice, AppServices services)
    : DownloadItemViewModel(voice, services.InstalledVoices, services.VoiceInstaller, services.Loggers.CreateLogger<VoiceItemViewModel>())
{
    public string Title { get; } = Texts.Get("Voice: {0}", Language.Get(voice.TargetLanguage));

    public override string ConsentText { get; } = Texts.Get(
        "This downloads up to {0} from huggingface.co, so that the app can read {1} aloud. The voice is by {2} and licensed under {3}.",
        FormatSize(voice.TotalSize), Language.Get(voice.TargetLanguage), voice.Author, voice.License);

    public override string RemovalText => Texts.Get("Remove this voice? You need internet access to download it again.");

    public override string RemoveLabel => Texts.Get("Remove voice");

    protected override Task UnloadAsync() => services.Voices.UnloadAsync();
}
