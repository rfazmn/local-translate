using System.Globalization;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.Core.Languages;

public sealed record Language(string Code, string EnglishName, string NativeName, string Sample = "")
{
    public static IReadOnlyList<Language> All { get; } =
    [
        new("cs", "Czech", "Čeština", "Dobré ráno! Dnes je moc hezké počasí a jedeme do města s našimi přáteli."),
        new("da", "Danish", "Dansk", "Godmorgen! Vejret er meget fint i dag, og vi tager til byen med vores venner."),
        new("nl", "Dutch", "Nederlands", "Goedemorgen! Het weer is vandaag heel mooi en wij gaan met onze vrienden naar de stad."),
        new("en", "English", "English", "Good morning! The weather is very nice today and we are going to the city with our friends."),
        new("fi", "Finnish", "Suomi", "Hyvää huomenta! Sää on tänään oikein kaunis, ja menemme kaupunkiin ystäviemme kanssa."),
        new("fr", "French", "Français", "Bonjour ! Il fait très beau aujourd'hui et nous allons en ville avec nos amis."),
        new("de", "German", "Deutsch", "Guten Morgen! Das Wetter ist heute sehr schön und wir fahren mit unseren Freunden in die Stadt."),
        new("hu", "Hungarian", "Magyar", "Jó reggelt! Ma nagyon szép az idő, és a városba megyünk a barátainkkal."),
        new("id", "Indonesian", "Bahasa Indonesia", "Selamat pagi! Cuaca hari ini sangat bagus dan kami pergi ke kota bersama teman-teman kami."),
        new("it", "Italian", "Italiano", "Buongiorno! Oggi il tempo è molto bello e andiamo in città con i nostri amici."),
        new("pt", "Portuguese", "Português", "Bom dia! Hoje o tempo está muito bom e nós vamos à cidade com os nossos amigos."),
        new("ru", "Russian", "Русский", "Доброе утро! Сегодня очень хорошая погода, и мы едем в город с нашими друзьями."),
        new("es", "Spanish", "Español", "¡Buenos días! Hoy hace muy buen tiempo y vamos a la ciudad con nuestros amigos."),
        new("sv", "Swedish", "Svenska", "God morgon! Vädret är mycket fint idag och vi åker till staden med våra vänner."),
        new("tr", "Turkish", "Türkçe", "Günaydın! Bugün hava çok güzel ve arkadaşlarımızla şehre gidiyoruz."),
        new("uk", "Ukrainian", "Українська", "Доброго ранку! Сьогодні дуже гарна погода, і ми їдемо до міста з нашими друзями."),
    ];

    public static IReadOnlyList<Language> ByName => [.. All.OrderBy(l => l.ToString(), StringComparer.Create(CultureInfo.GetCultureInfo(Texts.Language), CompareOptions.None))];

    public static bool IsKnown(string code) => All.Any(l => l.Code == code);

    public static Language Get(string code) => All.FirstOrDefault(l => l.Code == code) ?? new Language(code, code, code);

    public static Language? Find(string code)
    {
        var main = code.Split('_', '-')[0].ToLowerInvariant();
        return All.FirstOrDefault(l => l.Code == main || CultureInfo.GetCultureInfo(l.Code).ThreeLetterISOLanguageName == main);
    }

    public override string ToString() => Texts.Get(EnglishName);
}
