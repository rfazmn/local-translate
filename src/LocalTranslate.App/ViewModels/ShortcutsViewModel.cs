using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ShortcutsViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly SettingsViewModel _settings;

    public ShortcutsViewModel(AppServices services, SettingsViewModel settings)
    {
        _services = services;
        _settings = settings;
        var current = services.Settings.Current;
        Translate = Create(
            Texts.Get("Show the translation"),
            Texts.Get("Select text in any app and press this. A popup shows the translation."),
            services.Hotkeys.Translate, HotkeyGesture.Default, current.Hotkey, (s, keys) => s with { Hotkey = keys });
        Replace = Create(
            Texts.Get("Replace my text"),
            Texts.Get("Write in your language, select the text and press this. The translation takes its place. Press it again on the translation to get your text back."),
            services.Hotkeys.Replace, HotkeyGesture.DefaultReplace, current.ReplaceHotkey, (s, keys) => s with { ReplaceHotkey = keys });
        Area = Create(
            Texts.Get("Translate an area of the screen"),
            Texts.Get("Draw a box around text in a picture, a video, a scanned document or a game."),
            services.Hotkeys.Area, HotkeyGesture.DefaultArea, current.AreaHotkey, (s, keys) => s with { AreaHotkey = keys });
        ReadAloud = Create(
            Texts.Get("Read aloud"),
            Texts.Get("Select text and press this to hear it in its own language. Press it again to stop."),
            services.Hotkeys.ReadAloud, HotkeyGesture.DefaultReadAloud, current.ReadAloudHotkey, (s, keys) => s with { ReadAloudHotkey = keys });
        Open = Create(
            Texts.Get("Open Local Translate"),
            Texts.Get("Opens this window from anywhere."),
            services.Hotkeys.Open, HotkeyGesture.DefaultOpen, current.OpenHotkey, (s, keys) => s with { OpenHotkey = keys });
        Items = [Translate, Replace, Area, ReadAloud, Open];
        settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.ShowContextMenuButton))
            {
                OnPropertyChanged(nameof(UsageHint));
            }
        };
    }

    public IReadOnlyList<ShortcutViewModel> Items { get; }
    public ShortcutViewModel Translate { get; }
    public ShortcutViewModel Replace { get; }
    public ShortcutViewModel Area { get; }
    public ShortcutViewModel ReadAloud { get; }
    public ShortcutViewModel Open { get; }

    public bool IsCapturing => Capturing is not null;

    private ShortcutViewModel? Capturing => Items.FirstOrDefault(i => i.IsCapturing);

    public string UsageHint => TranslateHint + (Replace.ActiveKeys is { } replace ? " " + Texts.Get("{0} replaces the text with its translation.", replace) : "");

    private string TranslateHint => (Translate.ActiveKeys, _settings.ShowContextMenuButton) switch
    {
        ({ } keys, true) => Texts.Get("In other apps, select text and press {0}, or right-click it and choose Translate.", keys),
        ({ } keys, false) => Texts.Get("In other apps, select text and press {0}. A right-click button can be turned on in Settings.", keys),
        (null, true) => Texts.Get("In other apps, right-click selected text and choose Translate. The shortcut for this is off, see Shortcuts."),
        _ => Texts.Get("The shortcut for translating selected text is off. Choose one on the Shortcuts page."),
    };

    public event EventHandler? Changed;

    public void Activate()
    {
        foreach (var item in Items)
        {
            item.Activate();
        }

        NotifyChanged();
    }

    [RelayCommand]
    private void Capture(ShortcutViewModel item)
    {
        var isAlreadyCapturing = item.IsCapturing;
        StopCapture();
        if (isAlreadyCapturing)
        {
            return;
        }

        foreach (var other in Items)
        {
            other.Pause();
        }

        item.Message = Texts.Get("Esc cancels.");
        item.IsCapturing = true;
    }

    public void StopCapture()
    {
        if (Capturing is { } item)
        {
            item.IsCapturing = false;
            item.Message = "";
            Activate();
        }
    }

    public void Press(HotkeyModifiers modifiers, string key)
    {
        if (Capturing is not { } item)
        {
            return;
        }

        var gesture = new HotkeyGesture(modifiers, key);
        if (gesture.Problem is { } problem)
        {
            item.Message = problem == HotkeyProblem.TypingKey
                ? Texts.Get("Hold Ctrl, Alt or Win as well, because this key is needed for typing.")
                : Texts.Get("This combination is needed for copying and pasting.");
            return;
        }

        if (Items.FirstOrDefault(i => i != item && i.Gesture == gesture) is { } other)
        {
            item.Message = Texts.Get("{0} is already used for “{1}”.", _services.KeyLabels.Describe(gesture), other.Title);
            return;
        }

        StopCapture();
        item.TryUse(gesture);
        NotifyChanged();
    }

    [RelayCommand]
    private void TurnOff(ShortcutViewModel item)
    {
        StopCapture();
        item.TurnOff();
        NotifyChanged();
    }

    [RelayCommand]
    private void Reset()
    {
        StopCapture();
        foreach (var item in Items)
        {
            item.Pause();
        }

        foreach (var item in Items)
        {
            if (!item.TryUse(item.Standard))
            {
                item.Activate();
            }
        }

        NotifyChanged();
    }

    private ShortcutViewModel Create(
        string title, string description, IGlobalHotkey hotkey, HotkeyGesture standard, string saved, Func<AppSettings, string, AppSettings> change) =>
        new(title, description, hotkey, _services.KeyLabels, standard, saved, keys => _services.Settings.Save(change(_services.Settings.Current, keys)));

    private void NotifyChanged()
    {
        OnPropertyChanged(nameof(UsageHint));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
