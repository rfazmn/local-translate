using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.Core.Translation;

public sealed record TranslationResult(string Text, LanguagePair Pair, TimeSpan Elapsed, bool IsBridged = false)
{
    public string Direction => IsBridged ? Texts.Get("{0} through English", Describe(Pair)) : Describe(Pair);

    public static string Describe(LanguagePair pair) => $"{Language.Get(pair.Source)} → {Language.Get(pair.Target)}";
}
