using System.Globalization;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Infrastructure.Models;
using Xunit;

namespace LocalTranslate.Tests;

[Collection(nameof(TextsTests))]
[CollectionDefinition(nameof(TextsTests), DisableParallelization = true)]
public partial class TextsTests
{
    private static readonly string[] NotTranslated = ["OK", "Local Translate", "Local Translate popup", "Local Translate notice", "Local Translate button"];

    public static TheoryData<string> Translated => [.. Texts.Languages.Keys.Where(l => l != Texts.English)];

    [Theory]
    [MemberData(nameof(Translated))]
    public void Read_EveryTextOfTheApp_IsTranslated(string language)
    {
        var translations = Texts.Read(language);
        var used = FindUsed();
        Assert.True(used.Count > 200);
        Assert.Empty(used.Except(translations.Keys));
        Assert.Empty(translations.Keys.Except(used));
        Assert.All(translations, t => Assert.False(string.IsNullOrWhiteSpace(t.Value)));
        Assert.All(translations, t => Assert.Equal(Placeholders(t.Key), Placeholders(t.Value)));
    }

    [Fact]
    public void Windows_VisibleTexts_CanBeTranslated()
    {
        var fixedTexts = Sources("*.axaml").SelectMany(s => VisibleText().Matches(s)).Select(m => m.Groups[1].Value);
        Assert.Empty(fixedTexts.Except(NotTranslated).Distinct());
    }

    [Fact]
    public void Code_AssignedTexts_CanBeTranslated() =>
        Assert.Empty(Sources("*ViewModel.cs").SelectMany(s => AssignedText().Matches(s)).Select(m => m.Value));

    [Theory]
    [InlineData("", "tr-TR", "tr")]
    [InlineData("", "en-US", "en")]
    [InlineData("", "ja-JP", "en")]
    [InlineData("en", "tr-TR", "en")]
    [InlineData("tr", "en-US", "tr")]
    [InlineData("xx", "tr-TR", "tr")]
    public void Choose_SettingOrWindows_GivesTheLanguage(string setting, string culture, string expected) =>
        Assert.Equal(expected, Texts.Choose(setting, CultureInfo.GetCultureInfo(culture)));

    [Fact]
    public void Use_Turkish_ChangesTextsAndLanguageNames()
    {
        try
        {
            Texts.Use("tr");
            Assert.Equal("Almanca", Language.Get("de").ToString());
            Assert.Equal("3 çeviri", Texts.Get("{0} translations", 3));
            Assert.Equal("Not a text of the app", Texts.Get("Not a text of the app"));
            Assert.Equal(["Almanca", "Çekçe", "Danca"], Language.ByName.Take(3).Select(l => l.ToString()));
        }
        finally
        {
            Texts.Use(Texts.English);
        }

        Assert.Equal("German", Language.Get("de").ToString());
    }

    private static HashSet<string> FindUsed()
    {
        var inCode = Sources("*.cs").SelectMany(s => UsedInCode().Matches(s))
            .SelectMany(m => m.Groups.Cast<Group>().Skip(1).Where(g => g.Success)).Select(g => Regex.Unescape(g.Value));
        var inWindows = Sources("*.axaml").SelectMany(s => UsedInWindows().Matches(s)).Select(m => m.Groups[1].Value);
        return [.. inCode, .. inWindows, .. Language.All.Select(l => l.EnglishName), .. new EmbeddedModelCatalog().Models.Concat(new EmbeddedModelCatalog().Voices).Select(m => m.Description), "Added by you from disk."];
    }

    private static string Placeholders(string text) => string.Join(' ', Placeholder().Matches(text).Select(m => m.Value).Order(StringComparer.Ordinal).Distinct());

    private static IEnumerable<string> Sources(string pattern)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "LocalTranslate.slnx")))
        {
            folder = folder.Parent!;
        }

        return Directory.EnumerateFiles(Path.Combine(folder.FullName, "src"), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText);
    }

    [GeneratedRegex("""Texts\.Get\(\s*(?:[^"()]*\?\s*)?"((?:[^"\\]|\\.)*)"(?:\s*:\s*"((?:[^"\\]|\\.)*)")?""")]
    private static partial Regex UsedInCode();

    [GeneratedRegex(@"\{v:Text '([^']*)'\}")]
    private static partial Regex UsedInWindows();

    [GeneratedRegex(@"(?<![\w.])(?:Text|Content|Header|Title|PlaceholderText|ToolTip\.Tip|AutomationProperties\.(?:Name|HelpText))=""([^""{]*\p{L}{2}[^""]*)""")]
    private static partial Regex VisibleText();

    [GeneratedRegex("""\b(?!const\b)\w+ (?:=|\+=) \$?"[^"{]*\p{L}{2} ?[^"]*";""")]
    private static partial Regex AssignedText();

    [GeneratedRegex(@"\{\d[^}]*\}")]
    private static partial Regex Placeholder();
}
