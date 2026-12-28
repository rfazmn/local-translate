using System.Globalization;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;
using LocalTranslate.Core.Voices;
using LocalTranslate.Core.Words;
using LocalTranslate.Engines.Onnx;
using LocalTranslate.Engines.Voices;
using LocalTranslate.Infrastructure.Logging;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using LocalTranslate.Platform.Windows.Input;
using LocalTranslate.Platform.Windows.Screen;
using LocalTranslate.Platform.Windows.Selection;
using LocalTranslate.Platform.Windows.Shell;
using LocalTranslate.Platform.Windows.Speech;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App;

public sealed class AppServices : IDisposable
{
    private readonly MessageThread _messages;
    private readonly HttpClient _http;

    private readonly HistoryStore _history;

    public AppServices()
    {
        Paths = new AppPaths();
        Loggers = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(Paths.Logs)));
        Settings = new SettingsStore(Paths, Loggers.CreateLogger<SettingsStore>());
        Texts.Use(Texts.Choose(Settings.Current.AppLanguage, CultureInfo.CurrentUICulture));

        Words = new WordListStore(Paths, Loggers.CreateLogger<WordListStore>());
        History = _history = new HistoryStore(Paths, Loggers.CreateLogger<HistoryStore>());
        Catalog = new EmbeddedModelCatalog();
        var store = new InstalledModelStore(Paths, Loggers.CreateLogger<InstalledModelStore>());
        Installed = store;
        var voices = new InstalledModelStore(Paths.Voices, Loggers.CreateLogger<InstalledModelStore>());
        InstalledVoices = voices;
        _http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("LocalTranslate");
        Translator = new TranslationService(store, Settings, [new OnnxMarianEngineFactory()], Loggers.CreateLogger<TranslationService>(), words: Words);
        Installer = new ModelInstaller(_http, Paths, store, Loggers.CreateLogger<ModelInstaller>()) { BeforeReplace = Translator.UnloadAsync };
        var reader = new MarianFolderReader();
        Importer = new ModelImporter(Paths, store, reader, Loggers.CreateLogger<ModelImporter>());

        Hub = new HuggingFaceHub(_http, Paths, reader, Loggers.CreateLogger<HuggingFaceHub>());

        _messages = new MessageThread();
        Hotkeys = new AppHotkeys(_messages);
        KeyLabels = new KeyLabels();
        ContextMenu = new ContextMenuWatcher(_messages, Loggers.CreateLogger<ContextMenuWatcher>());
        var selection = new WindowsSelectionReader(_messages, Settings, Loggers.CreateLogger<WindowsSelectionReader>());
        Selection = selection;
        Replacer = selection;
        ScreenCapture = new ScreenCapture();
        TextRecognizer = new WindowsTextRecognizer();
        ScreenText = new ScreenTextReader(TextRecognizer, Settings);
        Voices = new VoiceSpeaker(voices, new WindowsSoundPlayer(), Settings, [new KittenVoiceEngineFactory()], Loggers.CreateLogger<VoiceSpeaker>());
        VoiceInstaller = new ModelInstaller(_http, Paths, voices, Loggers.CreateLogger<ModelInstaller>()) { BeforeReplace = Voices.UnloadAsync };
        PopupDismissal = new PopupDismissal();
        Startup = new StartupRegistration(Environment.ProcessPath!);
    }

    public AppPaths Paths { get; }
    public ILoggerFactory Loggers { get; }
    public ISettingsStore Settings { get; }
    public IWordList Words { get; }
    public IHistory History { get; }
    public IModelCatalog Catalog { get; }
    public IInstalledModels Installed { get; }
    public IInstalledModels InstalledVoices { get; }
    public IModelInstaller Installer { get; }
    public IModelInstaller VoiceInstaller { get; }
    public IModelImporter Importer { get; }
    public IModelHub Hub { get; }
    public TranslationService Translator { get; }
    public AppHotkeys Hotkeys { get; }
    public IKeyLabels KeyLabels { get; }
    public IContextMenuWatcher ContextMenu { get; }
    public ISelectionReader Selection { get; }
    public ISelectionReplacer Replacer { get; }
    public IScreenCapture ScreenCapture { get; }
    public ITextRecognizer TextRecognizer { get; }
    public ScreenTextReader ScreenText { get; }
    public VoiceSpeaker Voices { get; }
    public IPopupDismissal PopupDismissal { get; }
    public IStartupRegistration Startup { get; }

    public void Dispose()
    {
        Hotkeys.Dispose();
        ContextMenu.Dispose();
        _messages.Dispose();
        Voices.Dispose();
        Translator.Dispose();
        _history.Dispose();
        _http.Dispose();
        Loggers.Dispose();
    }
}
