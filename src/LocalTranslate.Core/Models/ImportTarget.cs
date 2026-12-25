using LocalTranslate.Core.Languages;

namespace LocalTranslate.Core.Models;

public sealed record ImportTarget(Language Language, IReadOnlyList<string> Markers);
