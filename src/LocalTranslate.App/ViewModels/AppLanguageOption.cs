namespace LocalTranslate.App.ViewModels;

public sealed record AppLanguageOption(string Code, string Name)
{
    public override string ToString() => Name;
}
