using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class LaughterScriptTests
{
    [Theory]
    [InlineData("Hahaha, ", "en", "uk", "Хахаха, ")]
    [InlineData("hehe 😂", "en", "ru", "хехе 😂")]
    [InlineData("ХАХА ", "ru", "en", "HAHA ")]
    [InlineData("хіхі", "uk", "tr", "hihi")]
    [InlineData("hahaha ", "en", "tr", "hahaha ")]
    [InlineData("хаха", "uk", "ru", "хаха")]
    [InlineData("lol :) ", "en", "ru", "lol :) ")]
    [InlineData(" #hahaha", "en", "ru", " #hahaha")]
    [InlineData(" https://hehe.com/hoho", "en", "uk", " https://hehe.com/hoho")]
    public void Fit_Laughter_UsesTheAlphabetOfTheTarget(string text, string source, string target, string expected) =>
        Assert.Equal(expected, LaughterScript.Fit(text, new LanguagePair(source, target)));
}
