using System.Collections.Frozen;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace LocalTranslate.Core.Localization;

public static class Texts
{
    public const string English = "en";

    private static FrozenDictionary<string, string> _translations = FrozenDictionary<string, string>.Empty;

    public static IReadOnlyDictionary<string, string> Languages { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [English] = "English",
        ["tr"] = "Türkçe",
    };

    public static string Language { get; private set; } = English;

    public static string Choose(string setting, CultureInfo uiCulture) =>
        Languages.ContainsKey(setting) ? setting
        : Languages.ContainsKey(uiCulture.TwoLetterISOLanguageName) ? uiCulture.TwoLetterISOLanguageName
        : English;

    public static void Use(string language)
    {
        _translations = language == English ? FrozenDictionary<string, string>.Empty : Read(language).ToFrozenDictionary(StringComparer.Ordinal);
        Language = language;
    }

    public static string Get(string english) => _translations.GetValueOrDefault(english, english);

    public static string Get(string english, params object[] values) => string.Format(CultureInfo.CurrentCulture, Get(english), values);

    public static Dictionary<string, string> Read(string language)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Localization.{language}.json")
            ?? throw new ArgumentException($"There are no texts for '{language}'.", nameof(language));
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
    }
}
