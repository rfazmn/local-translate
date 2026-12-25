using System.Numerics;
using CommunityToolkit.Mvvm.ComponentModel;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ShortcutViewModel(
    string title, string description, IGlobalHotkey hotkey, IKeyLabels labels, HotkeyGesture standard, string saved, Action<string> save) : ObservableObject
{
    public string Title => title;
    public string Description => description;
    public HotkeyGesture Standard => standard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Display), nameof(Keys), nameof(HasKeys), nameof(IsOn))]
    public partial HotkeyGesture? Gesture { get; private set; } = HotkeyGesture.TryParse(saved, out var gesture) ? gesture : null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Display), nameof(Keys), nameof(HasKeys), nameof(CanTurnOff))]
    public partial bool IsCapturing { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Message { get; set; } = "";

    public bool IsOn => Gesture is not null;
    public bool CanTurnOff => IsOn && !IsCapturing;
    public bool HasMessage => Message.Length > 0;
    public string Display => IsCapturing ? Texts.Get("Press the keys…") : Gesture is null ? Texts.Get("Off") : labels.Describe(Gesture);
    public IReadOnlyList<string> Keys => IsCapturing || Gesture is null ? [] : labels.Describe(Gesture).Split('+', BitOperations.PopCount((uint)Gesture.Modifiers) + 1);
    public bool HasKeys => Keys.Count > 0;
    public string? ActiveKeys { get; private set; }

    public void Activate()
    {
        ActiveKeys = Gesture is not null && hotkey.TryRegister(Gesture) ? labels.Describe(Gesture) : null;
        if (Gesture is not null && ActiveKeys is null)
        {
            Message = Texts.Get("{0} is already in use by another program. Choose a different combination.", labels.Describe(Gesture));
        }
    }

    public void Pause() => hotkey.Release();

    public bool TryUse(HotkeyGesture gesture)
    {
        if (!hotkey.TryRegister(gesture))
        {
            Message = Texts.Get("{0} is already in use by Windows or another program.", labels.Describe(gesture));
            return false;
        }

        Set(gesture, gesture switch
        {
            { ConflictsWithAltGr: true } => Texts.Get("Ctrl+Alt also acts as AltGr, so this may block a character on your keyboard."),
            { TakesOverAppShortcut: true } => Texts.Get("Other apps cannot use this combination while Local Translate runs."),
            _ => "",
        });
        return true;
    }

    public void TurnOff()
    {
        hotkey.Release();
        Set(null, "");
    }

    private void Set(HotkeyGesture? gesture, string message)
    {
        Gesture = gesture;
        ActiveKeys = gesture is null ? null : labels.Describe(gesture);
        Message = message;
        OnPropertyChanged(nameof(CanTurnOff));
        save(gesture?.ToString() ?? "");
    }
}
