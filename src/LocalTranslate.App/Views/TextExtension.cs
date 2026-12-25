using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.Views;

public sealed class TextExtension(string english)
{
    public string ProvideValue() => Texts.Get(english);
}
