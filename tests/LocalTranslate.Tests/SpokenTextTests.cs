using LocalTranslate.Core.Languages;
using LocalTranslate.Engines.Voices;
using LocalTranslate.Infrastructure.Models;
using Xunit;

namespace LocalTranslate.Tests;

public class SpokenTextTests
{
    private static readonly Dictionary<string, SpeechProfile> Profiles = new()
    {
        ["de"] = GermanPronouncer.Profile,
        ["es"] = SpanishPronouncer.Profile,
        ["fi"] = FinnishPronouncer.Profile,
        ["fr"] = FrenchPronouncer.Profile,
        ["it"] = ItalianPronouncer.Profile,
        ["nl"] = DutchPronouncer.Profile,
        ["pt"] = PortuguesePronouncer.Profile,
        ["sv"] = SwedishPronouncer.Profile,
    };

    public static TheoryData<string> VoiceLanguages => [.. new EmbeddedModelCatalog().Voices.Select(v => v.TargetLanguage).Where(l => l != "en")];

    [Theory]
    [InlineData("85 aldım", "seksen beş aldım")]
    [InlineData("1.250 lira", "bin iki yüz elli lira")]
    [InlineData("1.299,90 TL", "bin iki yüz doksan dokuz virgül doksan lira")]
    [InlineData("%20 daha ucuz", "yüzde yirmi daha ucuz")]
    [InlineData("14.05.2026'da", "on dört mayıs iki bin yirmi altı'da")]
    [InlineData("saat 09:05", "saat dokuz sıfır beş")]
    [InlineData("saat 20:00", "saat yirmi")]
    [InlineData("3. katta", "üçüncü katta")]
    [InlineData("4. ve 24. gün", "dördüncü ve yirmi dördüncü gün")]
    [InlineData("-5 °C", "eksi beş derece")]
    [InlineData("10-15 kişi", "on on beş kişi")]
    [InlineData("0532", "sıfır beş üç iki")]
    [InlineData("1/2", "bir bölü iki")]
    [InlineData("Dr. Ayşe vb. gelir", "doktor Ayşe ve benzeri gelir")]
    [InlineData("TBMM ve NATO", "te be me me ve NATO")]
    [InlineData("HEPSİ BÜYÜK", "HEPSİ BÜYÜK")]
    [InlineData("99999999999999999999", "dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz dokuz")]
    public void Spell_TurkishText_WritesOutWhatIsNotAWord(string text, string expected) => Assert.Equal(expected, new SpokenText(TurkishPronouncer.Profile).Spell(text));

    [Theory]
    [InlineData("I got 85", "I got eighty five")]
    [InlineData("1,234,567", "one million two hundred thirty four thousand five hundred sixty seven")]
    [InlineData("in 1999", "in nineteen ninety nine")]
    [InlineData("in 2005", "in two thousand five")]
    [InlineData("in 2026", "in twenty twenty six")]
    [InlineData("in 1900", "in nineteen hundred")]
    [InlineData("the 1990s", "the nineteen nineties")]
    [InlineData("May 14", "May fourteenth")]
    [InlineData("2026-05-14", "May fourteenth, twenty twenty six")]
    [InlineData("8:30 PM", "eight thirty PM")]
    [InlineData("at 12:05", "at twelve oh five")]
    [InlineData("at 9am", "at nine AM")]
    [InlineData("$49.99", "forty nine dollars and ninety nine cents")]
    [InlineData("$1", "one dollar")]
    [InlineData("€3 million", "three million euros")]
    [InlineData("3.5 km", "three point five kilometers")]
    [InlineData("-5°C", "minus five degrees Celsius")]
    [InlineData("20%", "twenty percent")]
    [InlineData("the 23rd", "the twenty third")]
    [InlineData("10-15 people", "ten to fifteen people")]
    [InlineData("1/2 a mile", "one half a mile")]
    [InlineData("Dr. Smith vs. Jones", "Doctor Smith versus Jones")]
    public void Spell_EnglishText_WritesOutWhatIsNotAWord(string text, string expected) => Assert.Equal(expected, EnglishText.Spell(text));

    [Theory]
    [InlineData("merhaba dünya", "mˈɛrhaba dønjˈa")]
    [InlineData("güzel ağaç", "ɟyzˈæl ˈaːʧ")]
    [InlineData("değil, ışığı!", "dejˈɪl, ɯʃɯɯˈɯ!")]
    [InlineData("öğretmen dağ", "œːrɛtmˈæn dˈaː")]
    [InlineData("gidiyorum", "ɟidˈijoɾʊm")]
    [InlineData("teşekkür", "teʃekːˈør")]
    [InlineData("İstanbul'da IŞIK mı?", "ɪstˈanbʊlda ɯʃˈɯk mɯ?")]
    [InlineData("👍 café – naïve", "ʤafˈɛ— naivˈɛ")]
    [InlineData("👍", "")]
    public void Pronounce_TurkishText_GivesPhonemes(string text, string expected)
    {
        var phonemes = new TurkishPronouncer().Pronounce(text);
        Assert.Equal(expected, phonemes);
    }

    [Theory]
    [InlineData("es", "El 14.05.2026 a las 20:30: 1.250,5 kg", "El catorce de mayo de dos mil veintiséis a las veinte y treinta: mil doscientos cincuenta coma cinco kilogramos")]
    [InlineData("es", "1 €, 21 años, -5 °C, 100 %", "un euro, veintiuno años, menos cinco grados, cien por ciento")]
    [InlineData("it", "28 giorni, 10-15 €, Sig. Rossi", "ventotto giorni, dieci a quindici euro, signor Rossi")]
    [InlineData("pt", "O 5º dia de 1999, 20:00", "O quinto dia de mil novecentos e noventa e nove, vinte horas")]
    [InlineData("fr", "71, 80, 95 et 1.500", "soixante et onze, quatre-vingts, quatre-vingt quinze et mille cinq cent")]
    [InlineData("de", "Am 3. Mai 1999 um 9:05", "Am dritte Mai neunzehn hundert neun und neunzig um neun Uhr null fünf")]
    [InlineData("de", "1 €, 21 Tage, das war 2026. Danach", "ein Euro, ein und zwanzig Tage, das war zwei tausend sechs und zwanzig. Danach")]
    [InlineData("nl", "1850, 45 % en bijv. 3 km", "achttien vijftig, vijf en veertig procent en bijvoorbeeld drie kilometer")]
    [InlineData("sv", "Den 21 mars 1999, 1 kr", "Den tjugo ett mars nitton hundra nittio nio, en krona")]
    [InlineData("fi", "Esim. 12 €, 3. päivä", "esimerkiksi kaksitoista euroa, kolmas päivä")]
    public void Spell_OtherLanguages_WriteOutWhatIsNotAWord(string language, string text, string expected) =>
        Assert.Equal(expected, new SpokenText(Profiles[language]).Spell(text));

    [Theory]
    [InlineData("es", "La niña guardó cinco llaves en Madrid.", "la nˈiɲa ɣwaɾðˈo θˈinko ʎˈaβes em maðɾˈid.")]
    [InlineData("es", "¿Quién quiere jugar rápidamente?", "kjˈen kjˈeɾe xuɣˈaɾ rˈapiðamˈente?")]
    [InlineData("it", "La ragazza beve l'acqua della città.", "la raɡˈaʦːa bˈeve lˈakːwa dˌella ʧitːˈa.")]
    [InlineData("pt", "O avião chegou à cidade ontem.", "ʊ ˌaviˈɐ̃ʊ̃ ʃeɡˈow ˌaː sˌidˈaʤj ˈoŋtAŋ.")]
    [InlineData("fr", "Les enfants n'aiment pas l'école.", "lez ɑ̃fˈɑ̃ nˈɛm pa lekˈɔl.")]
    [InlineData("fr", "C'est un petit oiseau.", "sɛt œ̃ pətˈi wazˈo.")]
    [InlineData("de", "Der große Hund schläft im Garten.", "dɛɾ ɡɾˈoːsə hˈʊnt ʃlˈɛːft ɪm ɡˈaɾtən.")]
    [InlineData("de", "Ich habe dich gestern gesehen.", "ɪç hɑːbə dɪç ɡˈɛstɜn ɡəzˈeːən.")]
    [InlineData("nl", "Ik heb een groot huis gekocht.", "ɪk hɛp ən ɣrˈoːt hˈœys ɣəkˈɔxt.")]
    [InlineData("sv", "Jag vill köpa en sjö.", "jɑːɡ vɪl ɕˈøːpa ɛn sxˈøː.")]
    [InlineData("fi", "Hyvää päivää, kaikki!", "hˈyvæː pˈæivæː, kˈaikːɪ!")]
    public void Pronounce_OtherLanguages_GivesPhonemes(string language, string text, string expected) =>
        Assert.Equal(expected, KittenVoiceEngine.CreatePronouncer("", language).Pronounce(text));

    [Theory]
    [MemberData(nameof(VoiceLanguages))]
    public void Pronounce_AnyText_UsesOnlyKnownSymbols(string language)
    {
        const string Symbols = ";:,.!?—… \u0303ʣʥʦʨAIOQSTWYabcdefhijklmnopqrstuvwxyzɑɐɒæβɔɕçðʤəɚɛɜɟɡɥɨɪʝɯɰŋɳɲøθœɹɾʁʂʃʧʊʋʌɣɤχʎʒʔˈˌːʲħʑʏʉ";
        var pronouncer = KittenVoiceEngine.CreatePronouncer("", language);
        var letters = "abcdefghijklmnopqrstuvwxyzàáâãäåæçèéêëìíîïñòóôõöøùúûüýÿœşğıß";
        var random = new Random(5);
        for (var i = 0; i < 300; i++)
        {
            var word = string.Concat(Enumerable.Range(0, random.Next(1, 14)).Select(_ => letters[random.Next(letters.Length)]));
            Assert.All(pronouncer.Pronounce(word), c => Assert.Contains(c, Symbols));
        }

        Assert.Equal("", pronouncer.Pronounce("👍"));
        Assert.NotEmpty(pronouncer.Pronounce(Language.Get(language).Sample));
    }

    [Fact]
    public void Split_LongText_CutsAtPausesAndLosesNothing()
    {
        var text = string.Join(' ', Enumerable.Repeat("abc def, ghi jkl mno.", 12));
        var parts = PhonemeText.Split(text, 60).ToArray();
        Assert.All(parts, p => Assert.InRange(p.Length, 1, 60));
        Assert.All(parts, p => Assert.True(p[^1] is '.' or ','));
        Assert.Equal(text, string.Join(' ', parts));
        Assert.Equal(["aaaa", "aaaa", "aa"], PhonemeText.Split(new string('a', 10), 4));
        Assert.Empty(PhonemeText.Split(" ", 4));
    }
}
