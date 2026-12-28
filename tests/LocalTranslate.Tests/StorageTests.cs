using System.Globalization;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Words;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed partial class StorageTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private AppPaths Paths => new(_folder.Path);
    private SettingsStore OpenSettings() => new(Paths, NullLogger<SettingsStore>.Instance);

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Save_ChangedSettings_SurviveRestart()
    {
        var store = OpenSettings();
        store.Save(store.Current with { Hotkey = "Ctrl+Shift+F9", UnloadAfterMinutes = 12, UseClipboardFallback = false });
        Assert.Equal(store.Current, OpenSettings().Current);
    }

    private WordListStore OpenWords() => new(Paths, NullLogger<WordListStore>.Instance);

    [Fact]
    public void Save_Words_SurviveRestart()
    {
        OpenWords().Save([new WordEntry("en", "flag", "tr", "bayrak")]);
        Assert.Equal([new WordEntry("en", "flag", "tr", "bayrak")], OpenWords().Entries);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[null, {}, {\"firstLanguage\":\"xx\",\"first\":\"a\",\"secondLanguage\":\"en\",\"second\":\"b\"}]")]
    public void Load_DamagedWords_AreLeftOut(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Paths.WordsFile)!);
        File.WriteAllText(Paths.WordsFile, content);
        Assert.Empty(OpenWords().Entries);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"appLanguage\":null,\"hotkey\":null}")]
    [InlineData("{\"appLanguage\":\"xx\",\"areaHotkey\":\"\"}")]
    [InlineData("{\"hotkey\":\"nonsense\",\"replaceHotkey\":\"nonsense\",\"unloadAfterMinutes\":-5}")]
    public void Load_DamagedSettings_UsesSafeValues(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Paths.SettingsFile)!);
        File.WriteAllText(Paths.SettingsFile, content);
        var settings = OpenSettings().Current;
        Assert.Equal("Win+Alt+C", settings.Hotkey);
        Assert.Equal("", settings.AppLanguage);
        Assert.Equal("Win+Alt+A", settings.ReplaceHotkey);
        Assert.Equal("Win+Alt+V", settings.ReadAloudHotkey);
        Assert.InRange(settings.UnloadAfterMinutes, 0, 1440);
    }

    [Theory]
    [InlineData("xx", "en")]
    [InlineData("en", "en")]
    [InlineData("de", "xx")]
    [InlineData("tr", "tr")]
    public void Load_UnusableLanguages_AreReplaced(string home, string other)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Paths.SettingsFile)!);
        File.WriteAllText(Paths.SettingsFile, $"{{\"homeLanguage\":\"{home}\",\"otherLanguage\":\"{other}\"}}");
        var settings = OpenSettings().Current;
        Assert.True(Language.IsKnown(settings.HomeLanguage));
        Assert.True(Language.IsKnown(settings.OtherLanguage));
        Assert.NotEqual(settings.HomeLanguage, settings.OtherLanguage);
        Assert.Equal(Language.IsKnown(home) ? home : settings.HomeLanguage, settings.HomeLanguage);
    }

    [Fact]
    public void Load_FileIsLocked_StartsEmptyAndKeepsACopyLater()
    {
        OpenWords().Save([new WordEntry("en", "flag", "tr", "bayrak")]);
        WordListStore words;
        using (new FileStream(Paths.WordsFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            words = OpenWords();
            Assert.Empty(words.Entries);
        }

        words.Save([new WordEntry("en", "raid", "tr", "baskın")]);
        words.Save([]);
        Assert.Contains("bayrak", File.ReadAllText(Paths.WordsFile + ".damaged"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_FileIsLockedForAMoment_WaitsForIt()
    {
        OpenWords().Save([new WordEntry("en", "flag", "tr", "bayrak")]);
        var locked = new FileStream(Paths.WordsFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var opening = Task.Run(OpenWords, TestContext.Current.CancellationToken);
        await Task.Delay(150, TestContext.Current.CancellationToken);
        await locked.DisposeAsync();
        Assert.Single((await opening).Entries);
    }

    [Fact]
    public void Save_HotkeysTurnedOff_StayOff()
    {
        var store = OpenSettings();
        store.Save(store.Current with { Hotkey = "", ReplaceHotkey = "", ReadAloudHotkey = "" });
        Assert.Equal("", OpenSettings().Current.Hotkey);
        Assert.Equal("", OpenSettings().Current.ReplaceHotkey);
        Assert.Equal("", OpenSettings().Current.ReadAloudHotkey);
    }

    [Fact]
    public void Load_MissingSettings_KeepTheirDefaults()
    {
        var defaults = OpenSettings().Current;
        Directory.CreateDirectory(Path.GetDirectoryName(Paths.SettingsFile)!);
        File.WriteAllText(Paths.SettingsFile, "{\"showContextMenuButton\":false,\"homeLanguage\":null}");
        Assert.Equal(defaults with { ShowContextMenuButton = false }, OpenSettings().Current);
    }

    [Fact]
    public void Catalog_EveryLanguage_HasModelsToAndFromEnglish()
    {
        var pairs = new EmbeddedModelCatalog().Models.Select(m => m.Pair).ToArray();
        var expected = Language.All.Where(l => l.Code != "en")
            .SelectMany(l => new[] { new LanguagePair("en", l.Code), new LanguagePair(l.Code, "en") });
        Assert.Equal(expected.Order(Comparer<LanguagePair>.Create((a, b) => string.CompareOrdinal(a.ToString(), b.ToString()))),
            pairs.Order(Comparer<LanguagePair>.Create((a, b) => string.CompareOrdinal(a.ToString(), b.ToString()))));
    }

    [Fact]
    public void Catalog_Voices_SpeakOneKnownLanguageEach()
    {
        var voices = new EmbeddedModelCatalog().Voices;
        Assert.NotEmpty(voices);
        Assert.All(voices, v => Assert.True(Language.IsKnown(v.TargetLanguage) && v.Pair == LanguagePair.ForVoice(v.TargetLanguage)));
        Assert.Equal(voices.Count, voices.Select(v => v.TargetLanguage).Distinct().Count());
    }

    [Theory]
    [InlineData("tr-TR", "tr", "en")]
    [InlineData("pt-BR", "pt", "en")]
    [InlineData("de-AT", "de", "en")]
    [InlineData("en-US", "en", "tr")]
    [InlineData("ja-JP", "en", "tr")]
    public void CreateDefault_WindowsLanguage_ChoosesLanguages(string culture, string home, string other)
    {
        var settings = AppSettings.CreateDefault(CultureInfo.GetCultureInfo(culture));
        Assert.Equal((home, other), (settings.HomeLanguage, settings.OtherLanguage));
    }

    [Fact]
    public void Catalog_EveryEntry_IsPinnedHashedAndOpenlyLicensed()
    {
        string[] allowedLicenses = ["Apache-2.0", "MIT", "CC-BY-4.0"];
        var catalog = new EmbeddedModelCatalog();
        CatalogModel[] models = [.. catalog.Models, .. catalog.Voices];
        Assert.NotEmpty(models);
        Assert.Equal(models.Length, models.Select(m => m.Id).Distinct().Count());
        Assert.All(models, m =>
        {
            Assert.Matches(CommitHash(), m.Revision);
            Assert.Contains(m.License, allowedLicenses);
            Assert.NotEmpty(m.Attribution);
            Assert.All(m.Files, f =>
            {
                Assert.Matches(Sha256(), f.Sha256);
                Assert.True(f.Size > 0);
            });
        });
    }

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex CommitHash();

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex Sha256();
}
