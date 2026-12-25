using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Translation;

namespace LocalTranslate.App.ViewModels;

public sealed class MeaningItem(Meaning meaning, Action<string> choose)
{
    public string Text => meaning.Text;
    public string SameAs { get; } = string.Join(", ", meaning.SameAs);
    public string Dots { get; } = new string('●', meaning.Strength) + new string('○', 3 - meaning.Strength);

    public string Frequency => meaning.Strength switch
    {
        3 => Texts.Get("Common"),
        2 => Texts.Get("Less common"),
        _ => Texts.Get("Rare"),
    };

    public IRelayCommand ChooseCommand { get; } = new RelayCommand(() => choose(meaning.Text));
}
