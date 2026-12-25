using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;
using LocalTranslate.Core.Words;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public class TranslationServiceTests
{
    private readonly FakeEngineFactory _engines = new();
    private readonly ManualTimeProvider _time = new();

    private TranslationService Create(params string[] pairs) => Create(null, pairs);

    private TranslationService Create(IWordList? words, params string[] pairs)
    {
        var models = pairs.Select(p => Fake.Model(p[..2], p[3..])).ToArray();
        return new TranslationService(new FakeModels(models), new MemorySettings(new AppSettings { HomeLanguage = "tr", OtherLanguage = "en" }),
            [_engines], NullLogger<TranslationService>.Instance, _time, words);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("The weather is nice.", "en", "tr")]
    [InlineData("Bugün hava çok güzel.", "tr", "en")]
    [InlineData("xyzzy", "en", "tr")]
    public void ResolvePair_AnyText_ChoosesDirection(string text, string source, string target)
    {
        using var service = Create();
        Assert.Equal(new LanguagePair(source, target), service.ResolvePair(text));
    }

    [Fact]
    public async Task TranslateAsync_ChatText_KeepsLaughterEmojiAndStyle()
    {
        using var service = Create("tr-en");
        var seen = new List<string>();
        _engines.Translate = s =>
        {
            seen.Add(s);
            return "What a joke.";
        };
        var result = await service.TranslateAsync("hahaha ne şaka 😂\nhahaha", new LanguagePair("tr", "en"), Token);
        Assert.Equal("hahaha what a joke 😂\nhahaha", result.Text);
        Assert.Equal(["Ne şaka"], seen);
    }

    [Theory]
    [InlineData(true, "selam\nnasılsın", 2)]
    [InlineData(false, "selam nasılsın", 1)]
    public async Task TranslateAsync_LinesWithoutPunctuation_AreJoinedUnlessKept(bool keepLines, string expected, int sentences)
    {
        using var service = Create("tr-en");
        var count = 0;
        _engines.Translate = s =>
        {
            count++;
            return s;
        };
        var result = await service.TranslateAsync("selam\r\nnasılsın", new LanguagePair("tr", "en"), keepLines, Token);
        Assert.Equal((expected, sentences), (result.Text, count));
    }

    [Theory]
    [InlineData("Bugün hava çok güzel.", "tr", "en")]
    [InlineData("The weather is nice.", "en", "tr")]
    [InlineData("12:30", "tr", "en")]
    public void ResolvePair_OwnText_TreatsUnknownTextAsTheHomeLanguage(string text, string source, string target)
    {
        using var service = Create();
        Assert.Equal(new LanguagePair(source, target), service.ResolvePair(text, isOwnText: true));
    }

    [Fact]
    public async Task TranslateAsync_SeveralLines_TranslatesSentencesAndKeepsLayout()
    {
        using var service = Create("en-tr");
        var seen = new List<string>();
        _engines.Translate = s =>
        {
            seen.Add(s);
            return s.ToUpperInvariant();
        };
        var result = await service.TranslateAsync("The first one. The second one.\n\n1234\nThe end", null, Token);
        Assert.Equal("THE FIRST ONE. THE SECOND ONE.\n\n1234\nTHE END", result.Text);
        Assert.Equal(["The first one.", "The second one.", "The end"], seen);
    }

    [Fact]
    public async Task TranslateAsync_ModelChanges_KeepsOneModelInMemory()
    {
        using var service = Create("en-tr", "tr-en");
        await service.TranslateAsync("one", new LanguagePair("en", "tr"), Token);
        await service.TranslateAsync("two", new LanguagePair("en", "tr"), Token);
        Assert.Equal((1, 0), (_engines.Created, _engines.Disposed));

        await service.TranslateAsync("bir", new LanguagePair("tr", "en"), Token);
        Assert.Equal((2, 1), (_engines.Created, _engines.Disposed));

        await service.UnloadAsync();
        Assert.False(service.HasLoadedModel);
        Assert.Equal(2, _engines.Disposed);
    }

    [Fact]
    public async Task TestAsync_NewModel_TranslatesAndLeavesNothingLoaded()
    {
        using var service = Create("en-tr");
        await service.TranslateAsync("one", null, Token);
        var model = new FakeModels(Fake.Model("de", "es")).GetAll()[0];
        Assert.Equal("HALLO", await service.TestAsync(model, "hallo", Token));
        Assert.False(service.HasLoadedModel);
        Assert.Equal((2, 2), (_engines.Created, _engines.Disposed));
        Assert.Equal("ONE", (await service.TranslateAsync("one", null, Token)).Text);
    }

    [Fact]
    public async Task TestAsync_EngineFails_ThrowsAndUnloads()
    {
        using var service = Create();
        _engines.Translate = _ => throw new InvalidOperationException();
        var model = new FakeModels(Fake.Model("de", "es")).GetAll()[0];
        var problem = await Assert.ThrowsAsync<TranslationException>(() => service.TestAsync(model, "hallo", Token));
        Assert.Equal(TranslationFailure.EngineFailed, problem.Failure);
        Assert.False(service.HasLoadedModel);

        var unknown = model with { Manifest = model.Manifest with { Model = model.Info with { Backend = "unknown" } } };
        await Assert.ThrowsAsync<TranslationException>(() => service.TestAsync(unknown, "hallo", Token));
    }

    [Fact]
    public async Task IdleTimer_NoFurtherUse_UnloadsModel()
    {
        using var service = Create("en-tr");
        await service.TranslateAsync("one", null, Token);
        Assert.Equal(TimeSpan.FromMinutes(2), _time.DueTime);

        _time.Fire();
        Assert.False(service.HasLoadedModel);
        Assert.Equal(1, _engines.Disposed);
    }

    [Fact]
    public async Task IdleTimer_FiresDuringTranslation_KeepsModel()
    {
        using var service = Create("en-tr");
        _engines.Translate = s =>
        {
            Assert.Equal(Timeout.InfiniteTimeSpan, _time.DueTime);
            _time.Fire();
            return s;
        };
        await service.TranslateAsync("one", null, Token);
        Assert.True(service.HasLoadedModel);
        Assert.Equal(TimeSpan.FromMinutes(2), _time.DueTime);
    }

    [Fact]
    public async Task TranslateAsync_ModelMissing_ReportsPair()
    {
        using var service = Create("en-tr");
        var error = await Assert.ThrowsAsync<TranslationException>(() => service.TranslateAsync("bir", new LanguagePair("tr", "en"), Token));
        Assert.Equal(TranslationFailure.ModelNotInstalled, error.Failure);
        Assert.Equal(new LanguagePair("tr", "en"), error.Pair);
    }

    [Theory]
    [InlineData("  \n ", TranslationFailure.EmptyText)]
    [InlineData(null, TranslationFailure.TextTooLong)]
    public async Task TranslateAsync_UnusableText_ReportsReason(string? text, TranslationFailure expected)
    {
        using var service = Create("en-tr");
        text ??= new string('a', TranslationService.MaxTextLength + 1);
        var error = await Assert.ThrowsAsync<TranslationException>(() => service.TranslateAsync(text, null, Token));
        Assert.Equal(expected, error.Failure);
    }

    [Fact]
    public async Task TranslateAsync_EngineFails_HidesTextFromMessage()
    {
        using var service = Create("en-tr");
        _engines.Translate = s => throw new InvalidOperationException("boom");
        var error = await Assert.ThrowsAsync<TranslationException>(() => service.TranslateAsync("The secret", null, Token));
        Assert.Equal(TranslationFailure.EngineFailed, error.Failure);
        Assert.DoesNotContain("secret", error.Message);
    }

    [Theory]
    [InlineData("Guten Morgen, wie geht es dir heute?", "de", "tr")]
    [InlineData("Não sei onde fica a estação.", "pt", "tr")]
    [InlineData("Zeitung", "de", "tr", "de-en")]
    [InlineData("Zeitung", "en", "tr")]
    public void ResolvePair_LanguageOutsideTheSettings_GoesToTheHomeLanguage(string text, string source, string target, params string[] installed)
    {
        using var service = Create(installed);
        Assert.Equal(new LanguagePair(source, target), service.ResolvePair(text));
    }

    [Fact]
    public async Task TranslateAsync_NoDirectModel_GoesThroughEnglish()
    {
        using var service = Create("de-en", "en-tr");
        _engines.TranslateWith = (pair, s) => $"{s}[{pair}]";
        var result = await service.TranslateAsync("Hallo Welt", new LanguagePair("de", "tr"), Token);
        Assert.Equal("Hallo Welt[de→en][en→tr]", result.Text);
        Assert.True(result.IsBridged);
        Assert.Equal("German → Turkish through English", result.Direction);
        Assert.Equal((2, 0), (_engines.Created, _engines.Disposed));

        await service.TranslateAsync("Hello world", new LanguagePair("en", "tr"), Token);
        Assert.Equal((2, 1), (_engines.Created, _engines.Disposed));
    }

    [Fact]
    public async Task TranslateAsync_DirectModelInstalled_DoesNotUseEnglish()
    {
        using var service = Create("de-tr", "de-en", "en-tr");
        _engines.TranslateWith = (pair, s) => $"{s}[{pair}]";
        var result = await service.TranslateAsync("Hallo", new LanguagePair("de", "tr"), Token);
        Assert.Equal("Hallo[de→tr]", result.Text);
        Assert.False(result.IsBridged);
    }

    [Theory]
    [InlineData("German → Portuguese goes through English. Not installed yet: German → English, English → Portuguese.")]
    [InlineData("German → Portuguese goes through English. Not installed yet: English → Portuguese.", "de-en")]
    public async Task TranslateAsync_StepMissing_NamesIt(string expected, params string[] installed)
    {
        using var service = Create(installed);
        var error = await Assert.ThrowsAsync<TranslationException>(() => service.TranslateAsync("Hallo", new LanguagePair("de", "pt"), Token));
        Assert.Equal(TranslationFailure.ModelNotInstalled, error.Failure);
        Assert.Equal(expected, error.Message);
    }

    [Fact]
    public async Task TranslateAsync_TextGrows_TranslatesOnlyChangedSentences()
    {
        using var service = Create("en-tr");
        var seen = new List<string>();
        _engines.Translate = s =>
        {
            seen.Add(s);
            return s;
        };
        var pair = new LanguagePair("en", "tr");
        await service.TranslateAsync("One is here. Two", pair, Token);
        await service.TranslateAsync("One is here. Two is here.", pair, Token);
        Assert.Equal(["One is here.", "Two", "Two is here."], seen);

        await service.UnloadAsync();
        await service.TranslateAsync("One is here.", pair, Token);
        Assert.Equal(4, seen.Count);
    }

    [Fact]
    public async Task TranslateAsync_WordListChanges_AppliesItToTheSameText()
    {
        var words = new MemoryWordList();
        _engines.Translate = _ => "Ne şaka ama.";
        using var service = Create(words, "en-tr");
        var pair = new LanguagePair("en", "tr");
        Assert.Equal("haha ne şaka ama", (await service.TranslateAsync("haha what a joke", pair, Token)).Text);
        words.Save([new WordEntry("en", "what a joke", "tr", "ne şaka")]);
        Assert.Equal("haha ne şaka", (await service.TranslateAsync("haha what a joke", pair, Token)).Text);
    }

    [Fact]
    public async Task FindMeaningsAsync_BothModels_ConfirmsWithTheReverseModel()
    {
        _engines.Alternatives = (pair, text) => (pair.Source, text) switch
        {
            ("tr", "yüz") => [new("face", 0.6f), new("noise", 0.3f)],
            ("en", "face") => [new("yüz", 0.9f)],
            _ => [],
        };
        using var service = Create("tr-en", "en-tr");
        var meanings = await service.FindMeaningsAsync("yüz", new LanguagePair("tr", "en"), Token);
        Assert.Equal(["face"], meanings.Select(m => m.Text));
    }

    [Fact]
    public async Task FindMeaningsAsync_LongText_LoadsNothing()
    {
        using var service = Create("tr-en");
        Assert.Empty(await service.FindMeaningsAsync("Bu uzun bir cümle, sözlükte yok.", new LanguagePair("tr", "en"), Token));
        Assert.Equal(0, _engines.Created);
    }

    [Fact]
    public async Task FindMeaningsAsync_EngineFails_ReturnsNothing()
    {
        _engines.Alternatives = (_, _) => throw new InvalidOperationException();
        using var service = Create("tr-en");
        Assert.Empty(await service.FindMeaningsAsync("yüz", new LanguagePair("tr", "en"), Token));
    }
}
