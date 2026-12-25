using LocalTranslate.Core.Translation;
using Xunit;

namespace LocalTranslate.Tests;

public class AmountsTests
{
    [Theory]
    [InlineData("100 TL", "$100", "100 TL")]
    [InlineData("Fiyatı 1.250 TL oldu.", "That's $1,250.", "That's 1,250 TL.")]
    [InlineData("50₺ borcun var", "You owe me 50", "You owe me 50₺")]
    [InlineData("£20 only", "20 sadece", "£20 sadece")]
    [InlineData("100 lira verdim", "I gave him $100", "I gave him 100 lira")]
    [InlineData("I paid 50 euros", "50 Euro ödedim", "50 Euro ödedim")]
    [InlineData("I paid $50", "50 dolar ödedim", "50 dolar ödedim")]
    [InlineData("20 lira", "twenty lira", "twenty lira")]
    [InlineData("I have 3 cats", "3 kedim var", "3 kedim var")]
    [InlineData("5 TL ve 10 $", "$5 and $10", "5 TL and $10")]
    [InlineData("It costs $100.", "Es kostet 100 Dollar.", "Es kostet 100 Dollar.")]
    [InlineData("It costs $100.", "Es kostet 100 US-Dollar.", "Es kostet 100 US-Dollar.")]
    [InlineData("It costs $100.", "Cuesta 100 dólares.", "Cuesta 100 dólares.")]
    [InlineData("It costs $100.", "Stojí 100 dolarů.", "Stojí 100 dolarů.")]
    [InlineData("It costs $100.", "Коштує 100 доларів.", "Коштує 100 доларів.")]
    [InlineData("It costs €100.", "Es kostet 100 Euro.", "Es kostet 100 Euro.")]
    [InlineData("It costs €100.", "Se maksaa 100 euroa.", "Se maksaa 100 euroa.")]
    [InlineData("It costs £100.", "Es kostet 100 Pfund.", "Es kostet 100 Pfund.")]
    [InlineData("100 TL", "100 türkische Lira", "100 türkische Lira")]
    [InlineData("100 TL", "100 livres turques", "100 livres turques")]
    [InlineData("100 TL ödedim", "Ich habe 100 Dollar bezahlt", "Ich habe 100 TL bezahlt")]
    [InlineData("100 TL mi 100 $ mı?", "100 TL or $100?", "100 TL or $100?")]
    [InlineData("100 TL mi 100 $ mı?", "$100 or 100 TL?", "$100 or 100 TL?")]
    [InlineData("100 TL mi 100 $ mı?", "$100 or $100?", "$100 or 100 TL?")]
    [InlineData("1,5 $ ver, 15 kişiyiz", "We are 15 people, give $1.5", "We are 15 people, give $1.5")]
    [InlineData("1.250,50 TL", "$1,250.50", "1,250.50 TL")]
    [InlineData("€20 for visitors", "20 European visitors", "€20 European visitors")]
    [InlineData("It weighs 100 pounds", "100 pound ağırlığında", "100 pound ağırlığında")]
    public void Restore_Amounts_KeepTheirCurrency(string source, string translation, string expected) =>
        Assert.Equal(expected, Amounts.Restore(source, translation));
}
