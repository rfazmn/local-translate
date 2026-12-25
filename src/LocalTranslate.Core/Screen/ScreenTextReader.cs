using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Settings;

namespace LocalTranslate.Core.Screen;

public sealed class ScreenTextReader(ITextRecognizer recognizer, ISettingsStore settings)
{
    private const int MaxAttempts = 4;

    public async Task<ScreenText> ReadAsync(ScreenImage image, CancellationToken cancellationToken)
    {
        var (home, other) = (settings.Current.HomeLanguage, settings.Current.OtherLanguage);
        string[] expected = [home, other];
        var installed = recognizer.Languages;
        var candidates = new[] { other, home }.Concat(Language.All.Select(l => l.Code)).Distinct().Where(installed.Contains).Take(MaxAttempts).ToArray();
        if (candidates.Length == 0)
        {
            return new ScreenText(ScreenTextStatus.NoRecognizer, Missing: Language.Get(other));
        }

        var fallback = "";
        foreach (var language in candidates)
        {
            var text = TextLayout.Join(await recognizer.RecognizeAsync(image, language, cancellationToken).ConfigureAwait(false));
            if (!text.Any(char.IsLetterOrDigit))
            {
                continue;
            }

            if (LanguageDetector.Detect(text, expected) == language)
            {
                return new ScreenText(ScreenTextStatus.Success, text);
            }

            fallback = fallback.Length == 0 ? text : fallback;
        }

        var missing = LanguageDetector.Detect(fallback, expected) is { } detected && !installed.Contains(detected)
            ? detected
            : expected.FirstOrDefault(l => !installed.Contains(l));
        return new ScreenText(fallback.Length == 0 ? ScreenTextStatus.NoText : ScreenTextStatus.Success, fallback, missing is null ? null : Language.Get(missing));
    }
}
