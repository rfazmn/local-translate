using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Engines.Voices;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public class InstalledVoiceTests
{
    private static InstalledModel RequireVoice(string language)
    {
        var store = new InstalledModelStore(new AppPaths().Voices, NullLogger<InstalledModelStore>.Instance);
        var voice = store.Find(LanguagePair.ForVoice(language));
        Assert.SkipWhen(voice is null, $"The voice for '{language}' is not installed.");
        return voice;
    }

    [Theory]
    [InlineData("en", "The weather is nice today.", 1, 4)]
    [InlineData("tr", "Bugün hava çok güzel.", 1, 4)]
    [InlineData("tr", "Evet", 0.2, 2)]
    public void Speak_ShortSentence_GivesSpeechOfPlausibleLength(string language, string sentence, double shortest, double longest)
    {
        using var engine = new KittenVoiceEngineFactory().Create(RequireVoice(language));
        var sound = engine.Speak(sentence, TestContext.Current.CancellationToken);
        Assert.InRange((double)sound.Samples.Length / sound.SampleRate, shortest, longest);
        Assert.All(sound.Samples, s => Assert.InRange(s, -1.5f, 1.5f));
        Assert.True(sound.Samples.Max() > 0.05f);
        Assert.Empty(engine.Speak("👍", TestContext.Current.CancellationToken).Samples);
    }

    [Fact]
    public void Speak_Canceled_Stops()
    {
        using var engine = new KittenVoiceEngineFactory().Create(RequireVoice("tr"));
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
        var text = string.Join(' ', Enumerable.Repeat("Bugün hava çok güzel ve şehre gidiyoruz.", 12));
        Assert.ThrowsAny<OperationCanceledException>(() => engine.Speak(text, cancel.Token));
        Assert.NotEmpty(engine.Speak("Evet", TestContext.Current.CancellationToken).Samples);
    }

    [Theory]
    [InlineData("The end of the apple", "ði ˈɛnd ʌv ði ˈæpᵊl")]
    [InlineData("to eat, to go", "tʊ ˈit, tə ɡˈO")]
    [InlineData("I GAVE UP", "ˌI ɡˈAv ˈʌp")]
    [InlineData("the CEO said \"OK\".", "ðə sˈiˌiˈO sˈɛd ˈOkˈA.")]
    [InlineData("at 9 AM in the US", "æt nˈIn ˌAˈɛm ɪn ðə jˌuˈɛs")]
    [InlineData("Paris's mp3", "pˈɛɹəsᵻz ˌɛmpˈi θɹˈi")]
    public void Pronounce_EnglishText_GivesPhonemes(string text, string expected) =>
        Assert.Equal(expected, new EnglishPronouncer(RequireVoice("en").Directory).Pronounce(text));

    [Theory]
    [InlineData("Kevin", "kˈAvɪn")]
    [InlineData("Klein", "klˈAn")]
    public void Guess_WordOfTheReference_MatchesIt(string word, string expected)
    {
        var folder = RequireVoice("en").Directory;
        var model = new SpellingModel(Path.Combine(folder, KittenFiles.SpellingConfig), Path.Combine(folder, KittenFiles.SpellingWeights));
        Assert.Equal(expected, model.Guess(word));
    }
}
