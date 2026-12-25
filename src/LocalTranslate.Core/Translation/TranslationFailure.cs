namespace LocalTranslate.Core.Translation;

public enum TranslationFailure
{
    EmptyText,
    TextTooLong,
    SameLanguage,
    ModelNotInstalled,
    EngineFailed,
}
