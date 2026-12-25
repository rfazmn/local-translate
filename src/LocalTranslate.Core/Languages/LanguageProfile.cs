namespace LocalTranslate.Core.Languages;

internal sealed record LanguageProfile(string Code, string StrongLetters, string WeakLetters, HashSet<string> Words, string[] Endings);
