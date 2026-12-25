namespace LocalTranslate.Core.Translation;

public sealed record Meaning(string Text, IReadOnlyList<string> SameAs, int Strength);
