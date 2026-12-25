using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.ViewModels;

public sealed record SourceOption(Language? Language)
{
    public override string ToString() => Language?.ToString() ?? Texts.Get("Detect language");
}
