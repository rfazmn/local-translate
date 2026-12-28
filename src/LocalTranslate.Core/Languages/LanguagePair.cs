namespace LocalTranslate.Core.Languages;

public readonly record struct LanguagePair(string Source, string Target)
{
    private const string Bridge = "en";

    public static LanguagePair ForVoice(string language) => new(language, language);

    public bool NeedsBridge => Source != Bridge && Target != Bridge;

    public IReadOnlyList<LanguagePair> Steps =>
        NeedsBridge ? [new LanguagePair(Source, Bridge), new LanguagePair(Bridge, Target)] : [this];

    public override string ToString() => $"{Source}→{Target}";
}
