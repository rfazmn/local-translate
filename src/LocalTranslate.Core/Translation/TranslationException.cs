using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Translation;

public sealed class TranslationException(TranslationFailure failure, string message, LanguagePair? pair = null, Exception? inner = null)
    : Exception(message, inner)
{
    public TranslationFailure Failure { get; } = failure;
    public LanguagePair? Pair { get; } = pair;
}
