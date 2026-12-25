using System.Globalization;
using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Settings;

public sealed record AppSettings
{
    public string AppLanguage { get; init; } = "";

    public string HomeLanguage { get; init; } = "tr";

    public string OtherLanguage { get; init; } = "en";

    public string Hotkey { get; init; } = HotkeyGesture.Default.ToString();

    public string ReplaceHotkey { get; init; } = HotkeyGesture.DefaultReplace.ToString();

    public string AreaHotkey { get; init; } = HotkeyGesture.DefaultArea.ToString();

    public string ReadAloudHotkey { get; init; } = HotkeyGesture.DefaultReadAloud.ToString();

    public string OpenHotkey { get; init; } = HotkeyGesture.DefaultOpen.ToString();

    public int UnloadAfterMinutes { get; init; } = 2;

    public bool UseClipboardFallback { get; init; } = true;

    public bool ShowContextMenuButton { get; init; } = true;

    public bool KeepHistory { get; init; }

    public bool IsTrayNoticeShown { get; init; }

    public static AppSettings CreateDefault(CultureInfo uiCulture) =>
        uiCulture.TwoLetterISOLanguageName is var code && code != "en" && Language.IsKnown(code)
            ? new AppSettings { HomeLanguage = code, OtherLanguage = "en" }
            : new AppSettings { HomeLanguage = "en", OtherLanguage = "tr" };
}
