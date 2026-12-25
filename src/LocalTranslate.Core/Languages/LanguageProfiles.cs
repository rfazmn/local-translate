namespace LocalTranslate.Core.Languages;

internal static class LanguageProfiles
{
    private const string Cyrillic = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";

    public static LanguageProfile[] All { get; } =
    [
        new("en",
            StrongLetters: "",
            WeakLetters: "wy",
            Words: Set("""
                the a an and or but if of to in on at by for with from as is are was were be been being am
                it its this that these those he she we you they i me my your our their his her them us not no
                do does did have has had will would can could should may might must there here what which who
                when where why how all any some more most other than then so just only also about into over
                after before between out up down new one two first last many much very yes hello hi thanks
                thank please good morning world book computer page time people day make get go see use know
                """),
            Endings: ["ing", "tion", "sion", "ness", "ment", "ously", "ful", "able", "ible", "ally", "ity", "ed", "'s", "n't", "'re", "'ve", "'ll"]),
        new("tr",
            StrongLetters: "ğşı",
            WeakLetters: "çöü",
            Words: Set("""
                ve veya ile bir bu şu o da de ki mi mı mu mü için gibi kadar daha en çok az ama fakat ancak
                çünkü eğer ise değil var yok ne nasıl neden niçin nerede kim hangi ben sen biz siz onlar bana
                sana ona bize size onu bunu şunu benim senin onun bizim sizin her hiç hem ya olarak olan oldu
                olur olduğu sonra önce şimdi bugün yarın dün evet hayır merhaba selam teşekkürler teşekkür
                lütfen günaydın iyi kötü büyük yeni eski ilk son zaman gün yıl insan kitap bilgisayar sayfa
                kanka hadi haydi tamam abi hoca hocam nerdesin neredesin buradayım geldi geldim gitti maç oyun dostum canım lan bence sence acaba belki galiba tabii tabi peki işte
                dünya ev su iş yer şey göre karşı arasında üzerinde içinde tarafından bile sadece yani
                """),
            Endings: ["lar", "ler", "mak", "mek", "yor", "yorum", "yorsun", "yoruz", "dır", "dir", "dur", "dür", "tır", "tir",
                      "nın", "nin", "nun", "nün", "dan", "den", "tan", "ten", "ması", "mesi", "acak", "ecek", "mış", "miş", "lık", "lik", "ları", "leri", "sın", "sin", "sun", "sün"]),
        new("de",
            StrongLetters: "ß",
            WeakLetters: "äöü",
            Words: Set("""
                der die das den dem des ein eine einen einem einer eines und oder aber wenn weil dass ob nicht
                kein keine ich du er sie es wir ihr mich mir dich dir ihm ihn uns euch ihnen mein meine dein sein
                seine seiner ihre ihrer unser ist sind war waren bin bist hat haben habe hatte hatten wird werden
                wurde wurden kann können muss müssen soll sollen will wollen mit von zu zum zur im in am an auf
                aus bei für über unter nach vor durch gegen ohne um bis auch noch nur schon sehr mehr wie was wer
                wo wann warum hier dort heute morgen gestern jetzt immer nie ja nein bitte danke guten gute gut
                neue neuen diese dieser dieses jahr jahre zeit tag menschen leben haus wasser stadt hallo sich
                als so man alle andere zwei welt buch
                """),
            Endings: ["ung", "ungen", "lich", "liche", "lichen", "keit", "heit", "schaft", "isch", "ische", "ischen", "chen", "ieren", "iert", "sten"]),
        new("fr",
            StrongLetters: "œ",
            WeakLetters: "êèûîôëâ",
            Words: Set("""
                le la les un une des du de et ou mais si que qui quoi dont où ne pas plus je tu il elle on nous
                vous ils elles me te se lui leur leurs mon ma mes ton ta son sa ses notre votre ce cet cette ces
                est sont était étaient être été suis es ai as ont avait avoir fait faire peut peuvent dans sur
                sous avec sans pour par entre chez vers aussi très bien tout tous toute toutes comme quand
                comment pourquoi ici là aujourd demain hier oui non merci bonjour salut plaît au aux en y deux
                autre autres même après avant encore jamais toujours année temps jour homme monde livre ville
                l' d' qu' j' n' c' s' m' t' jusqu' lorsqu' aujourd'
                """),
            Endings: ["tion", "ment", "eux", "euse", "ique", "iques", "aient", "ait", "ées", "ée", "és", "elle", "eur", "eurs", "oir"]),
        new("es",
            StrongLetters: "ñ",
            WeakLetters: "óíáú",
            Words: Set("""
                el la los las un una unos unas y o pero si que de del al a en con sin por para como cuando donde
                quien cual no sí yo tú él ella nosotros ellos ellas usted ustedes me te se le les lo nos mi mis tu
                tus su sus nuestro este esta estos estas ese esa eso esto es son era eran ser sido soy eres está
                están estaba fue fueron ha han he hay había tiene tienen tener puede pueden hacer hace muy más
                menos también ya todo todos toda todas otro otra otros entre sobre hasta desde después antes
                ahora hoy mañana ayer aquí allí bien bueno buenos buenas gracias hola adiós porque qué cómo dos
                año años día tiempo vida mundo casa agua libro ciudad
                """),
            Endings: ["ción", "ciones", "dad", "mente", "ando", "iendo", "ado", "ada", "ados", "idad", "aron", "ieron"]),
        new("it",
            StrongLetters: "",
            WeakLetters: "òìù",
            Words: Set("""
                il lo la i gli le un uno una e ed o ma se che di del dello della dei degli delle a al allo alla
                ai agli alle da dal dalla dai in nel nella nei nelle con su sul sulla per tra fra non sì io tu lui
                lei noi voi loro mi ti si ci vi ne mio mia tuo suo sua suoi sue nostro questo questa questi queste
                quello quella è sono era erano essere stato stata sei ha hanno ho hai aveva avere può possono fare
                fa molto più meno anche già tutto tutti tutta tutte altro altra altri come quando dove chi quale
                cosa perché dopo prima ora oggi domani ieri qui là bene buono buona buongiorno grazie ciao prego
                due anno anni giorno tempo vita mondo casa acqua così libro città
                l' un' dell' nell' all' dall' sull' c' d' quest'
                """),
            Endings: ["zione", "zioni", "mente", "ando", "endo", "ato", "ata", "ati", "ità", "are", "ere", "ire", "tto", "tti"]),
        new("pt",
            StrongLetters: "ãõ",
            WeakLetters: "çâêôáíóú",
            Words: Set("""
                o a os as um uma uns umas e ou mas se que de do da dos das ao aos à às em no na nos nas num numa
                com sem por pelo pela para como quando onde quem qual não sim eu tu ele ela nós eles elas você
                vocês me te lhe lhes meu minha seu sua seus suas nosso este esta estes estas esse essa isso isto é
                são era eram ser sido sou está estão estava foi foram há tem têm ter tinha pode podem fazer faz
                muito mais menos também já todo todos toda todas outro outra outros entre sobre até desde depois
                antes agora hoje amanhã ontem aqui ali bem bom boa obrigado obrigada olá porque dois duas ano anos
                dia tempo vida mundo casa água livro cidade
                """),
            Endings: ["ção", "ções", "dade", "mente", "ando", "endo", "ado", "ada", "ados", "ável", "aram", "eram", "agem"]),
        new("nl",
            StrongLetters: "",
            WeakLetters: "",
            Words: Set("""
                de het een en of maar als dat die dit deze van in op aan met voor door bij naar uit over onder tussen
                tegen zonder om tot niet geen ik jij je hij zij ze wij we jullie u mij me hem haar ons hun hen mijn jouw
                zijn onze is was waren ben bent heeft hebben heb had hadden wordt worden werd werden kan kunnen moet
                moeten zal zullen wil willen zou ook nog al zeer erg heel meer veel wat wie waar wanneer waarom hoe hier
                daar vandaag morgen gisteren nu altijd nooit ja nee dank bedankt hallo goed goede nieuwe alle andere
                twee jaar tijd dag mensen leven huis water stad er te zich dan toen wereld boek weer sinds tijdens
                hoewel echter omdat zoals
                """),
            Endings: ["lijk", "lijke", "heid", "ing", "ingen", "isch", "ische", "tje", "eren", "aar", "oor", "aat"]),
        new("ru",
            StrongLetters: "ыэъё",
            WeakLetters: Cyrillic,
            Words: Set("""
                и в не на я что он с как это по но они мы из у за вы так же от о был для его привет спасибо она или если
                когда где кто почему здесь там только есть была было быть мне тебе её их ты мой твой наш уже ещё очень
                сегодня завтра вчера добрый доброе день до может год время мир
                """),
            Endings: []),
        new("sv",
            StrongLetters: "",
            WeakLetters: "åäö",
            Words: Set("""
                och att det som en ett på är av för med den till inte har de om jag var vi men du så kan från eller när
                ut år två över ska vill skulle mycket också efter nu här där alla bara hur vad vem varför idag imorgon
                igår tack hej god morgon ja nej min din hans hennes vår mig dig honom henne oss dem blir blev finns hade
                vara bra ny nya stor liten man mer än andra första tid dag liv värld hus vatten stad bok detta denna sig
                sin kommer får måste varit kunde under mellan mot själv många annat samt då vid sedan bli hos mest flera
                sådan utan igen dock
                """),
            Endings: ["ning", "ningar", "heten", "arna", "erna", "orna", "ande", "ende", "igt", "liga", "ligt", "are", "ade"]),
        new("da",
            StrongLetters: "øæ",
            WeakLetters: "å",
            Words: Set("""
                og at det som en et på er af for med den til ikke har de om jeg var vi men du så kan fra eller når ud år
                to over skal vil ville meget også efter nu her der alle bare hvordan hvad hvem hvorfor hvor morgen går
                tak hej god ja nej min din hans hendes vores jer mig dig ham hende os dem bliver blev findes havde være
                godt ny nye stor lille man mere end andre første tid dag liv verden hus vand by bog dette denne sig sin
                kommer får må været kunne skulle under mellem mod hvis selv mange andet samt da ved siden blive hos kun
                mest flere sådan uden igen
                """),
            Endings: ["ning", "ninger", "hed", "heden", "erne", "ende", "ede", "ligt", "lige", "else", "elser"]),
        new("fi",
            StrongLetters: "",
            WeakLetters: "äö",
            Words: Set("""
                ja on ei se että en hän oli mutta niin kuin minä sinä me te he tämä tuo joka mitä mikä kuka missä miksi
                miten koska jos kun vai tai myös vain nyt sitten vielä jo kaikki hyvin hyvä hyvää paljon enemmän ole
                olen olet olemme ovat olla olivat voi voin täytyy pitää minun sinun hänen meidän teidän heidän minua
                sinua tänään huomenna eilen kiitos hei moi kyllä päivä vuosi vuotta aika elämä maailma talo vesi
                kaupunki kirja uusi kaksi yksi ennen jälkeen kanssa mukaan kuten sekä eivät jotka jossa josta siitä
                siihen tämän jonka noin ilman saada tehdä koko kuitenkin muun muut useita aikana heillä ollut hänelle
                sen sitä niitä ne nämä monet monia usein lähes toinen toisen osa sanoi
                """),
            Endings: ["iin", "een", "ksi", "jen", "den", "tta", "ttä", "oon", "ien", "ssa", "ssä", "sta", "stä", "lla", "llä", "lta", "ltä", "lle", "inen", "isen", "ista", "minen", "nut", "nyt", "vat", "vät", "mme", "tte", "aan", "ään", "uun"]),
        new("cs",
            StrongLetters: "ěřůčšžťďň",
            WeakLetters: "áéíýú",
            Words: Set("""
                a v je se na to že s z do o i ve si jsem jsi jsou by byl byla bylo jako ale tak co kdo kde kdy jak proč
                když nebo ne ano už jen také pro po za od při který která které jeho její jejich můj moje tvůj náš váš
                ten ta tato tento mě mi ti ho mu nás vás jim být mít má mám máš může mohu musí velmi více dnes zítra
                včera teď tady tam všechno děkuji ahoj dobrý den dobré ráno rok čas život svět dům voda město kniha nový
                dva
                """),
            Endings: ["ost", "osti", "ání", "ení", "ého", "ému", "ých", "ým", "ová", "ství", "ovat", "ily", "ali"]),
        new("hu",
            StrongLetters: "őű",
            WeakLetters: "áéíóöúü",
            Words: Set("""
                a az és hogy nem is egy ez ezt azt van volt lesz de ha mint csak még már meg ki mi mit hol mikor hogyan
                miért aki ami amely vagy én te ő ti ők engem téged neki nekem neked nekünk ma holnap tegnap most itt ott
                igen jó nagyon sok több minden köszönöm szia reggelt napot kell lehet tud akar után előtt alatt között
                szerint új első két év idő nap élet világ ház víz város könyv
                """),
            Endings: ["ban", "ben", "nak", "nek", "val", "vel", "ból", "ből", "hoz", "hez", "höz", "tól", "től", "ról", "ről", "ság", "ség", "ott", "ett", "unk", "ünk"]),
        new("id",
            StrongLetters: "",
            WeakLetters: "",
            Words: Set("""
                yang dan di ke dari ini itu untuk dengan tidak adalah pada saya anda kamu dia kami kita mereka ada akan
                sudah telah bisa dapat juga atau tetapi tapi karena jika kalau seperti lebih sangat banyak semua satu
                dua orang hari tahun waktu baru baik selamat pagi siang malam terima kasih halo ya bukan apa siapa mana
                kapan mengapa bagaimana oleh dalam saat hanya masih harus besok kemarin sekarang sini sana rumah air
                kota buku dunia hidup aku mau tak lagi para tersebut antara sebuah secara ketika kali menjadi merupakan
                hingga sampai sebagai beberapa pun mungkin seorang setelah sebelum selama tempat negara bagian besar
                kecil membuat memiliki sedang tetap namun agar lain sering
                """),
            Endings: ["kan", "nya", "lah", "kah"]),
        new("uk",
            StrongLetters: "іїєґ",
            WeakLetters: "абвгдежзийклмнпрстуфхцчшщьюя",
            Words: Set("""
                і й в у не на я що він вона з як це по але вони ми із за ви так же від був була було бути для його її їх
                привіт дякую є та до або чи коли де хто чому тут там вже ще дуже сьогодні завтра вчора добрий доброго
                день мій твій наш мені тобі ти про якщо тільки також може рік час світ
                """),
            Endings: []),
    ];

    private static HashSet<string> Set(string words) =>
        words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
}
