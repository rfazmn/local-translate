using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Models;

public sealed record ImportDetails(string Name, LanguagePair Pair, string? TargetMarker);
