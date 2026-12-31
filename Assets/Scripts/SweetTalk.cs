using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DK
{
    /// <summary>
    /// What the game says in its candy look. The ordinary texts stay where they are used, and
    /// this stands between them and the screen: a text worth a joke has an entry of its own,
    /// found by its English version, and every other one has its grim words changed for sweet
    /// ones. The Polish words keep the gender of what they replace, so the sentences still agree.
    /// </summary>
    public static class SweetTalk
    {
        public static string Of(string english, string polish)
        {
            if (string.IsNullOrEmpty(english)) return Lang.Polish ? polish : english;
            if (Whole.TryGetValue(english, out var known)) return Lang.Polish ? known.Polish : known.English;
            return Reword(Lang.Polish ? polish : english);
        }

        /// <summary>For the checks: the ordinary English texts that have a sweet one of their own.</summary>
        public static IEnumerable<string> Known => Whole.Keys;

        // Most callers ask for the same few texts every frame.
        static readonly Dictionary<string, string> Reworded = new Dictionary<string, string>();

        static string Reword(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (Reworded.TryGetValue(text, out var done)) return done;
            if (Reworded.Count > 2000) Reworded.Clear();

            return Reworded[text] = Grim.Replace(text, found =>
            {
                string sweet = Words[found.Value];
                return char.IsUpper(found.Value[0]) ? char.ToUpper(sweet[0]) + sweet.Substring(1) : sweet;
            });
        }

        // ---------------------------------------------------------------- words

        static readonly Dictionary<string, string> Words = Pairs(
            // English
            "dungeon", "kingdom", "dungeons", "kingdoms", "heroes", "nibblers", "hero", "nibbler", "creatures", "sweeties", "creature", "sweetie",
            "gold", "sweets", "heart", "cake", "hearts", "cakes", "raids", "teatimes", "raid", "teatime", "imps", "jellies", "an imp", "a jelly", "imp", "jelly",
            "rock", "meringue", "vaults", "jars", "vault", "jar", "treasury", "sweet jar", "lair", "bed", "lairs", "beds", "hatchery", "bakery",
            "prison", "nursery", "captives", "toddlers", "captive", "toddler", "prisoner", "toddler", "prisoners", "toddlers", "treasuries", "sweet jars", "hatcheries", "bakeries", "blows", "tickles", "a tomb was opened, and its guards woke", "a pantry was opened, and somebody napping in it woke up", "ransom", "present", "slayer", "fan",
            "slay", "feed", "slain", "fed", "kill it", "tickle it", "killed", "gone home for supper", "died", "dozed off", "lava", "hot chocolate",
            "granite", "nougat", "guard post", "deckchair", "guard posts", "deckchairs", "training room", "slide", "traps", "tickle mats", "trap", "tickle mat",
            "commanders", "bosses", "commander", "boss", "end this commander", "feed this boss", "the High Marshal", "King Gobbler", "High Marshal", "King Gobbler",
            "First blood", "First cupcake", "never left the dungeon", "ate it to the last crumb", "fell here, bodyguard and all", "ate here until the buttons popped, bodyguard and all",
            "fell defending the castle", "fell asleep guarding the castle", "fell in battle", "dozed off halfway through a tickle fight", "seams", "caramel seams", "Works for the other keeper", "Bakes for the neighbour",
            "the other keeper's", "the neighbour's", "the other keeper", "the neighbour", "another keeper", "a neighbour", "storm", "stampede",
            "wrecked", "eaten", "the other keeper attacks", "the neighbour is coming with a fork", "the other keeper's attack has failed", "the neighbour goes home full",
            "in one war", "in one pillow fight", "army", "party", "damage", "nibbling", "scribes have mastered", "owls have worked out",
            "Break the other keeper's heart", "Eat the neighbour's cake", "Break another keeper's heart", "Eat a neighbour's cake",
            // polski
            "loch", "zakątek", "lochu", "zakątka", "w lochu", "w zakątku", "tym lochu", "tym zakątku", "jednym lochu", "jednym zakątku", "lochem", "zakątkiem", "lochy", "zakątki", "lochów", "zakątków",
            "serce", "ciasto", "serca", "ciasta", "sercu", "cieście", "sercem", "ciastem", "serc", "ciast",
            "bohater", "smakosz", "bohatera", "smakosza", "bohaterowi", "smakoszowi", "bohaterem", "smakoszem", "bohaterze", "smakoszu",
            "bohaterowie", "smakosze", "bohaterów", "smakoszy", "bohaterom", "smakoszom", "bohaterami", "smakoszami", "wrogowie", "smakosze",
            "stwór", "słodziak", "stwora", "słodziaka", "stworowi", "słodziakowi", "stworem", "słodziakiem", "stworze", "słodziaku",
            "stwory", "słodziaki", "stworów", "słodziaków", "stworom", "słodziakom", "stworami", "słodziakami", "stworach", "słodziakach",
            "złoto", "cukierki", "złota", "cukierków", "szt. złota", "cukierków", "sztuk złota", "cukierków", "sztuki złota", "cukierków", "zł", "cukierków",
            "najazd", "podwieczorek", "najazdu", "podwieczorku", "najazdem", "podwieczorkiem", "najazdy", "podwieczorki", "najazdów", "podwieczorków", "najazdom", "podwieczorkom", "najazdami", "podwieczorkami",
            "najazdach", "podwieczorkach", "ciosy", "łaskotki", "ciosów", "łaskotek", "treningu", "zjeżdżalni", "ciężko ranny", "bardzo objedzony", "dniu wypłaty", "dniu kieszonkowego", "szturm", "wyścig do ciasta", "chochlik", "żelek", "chochlika", "żelka", "chochlikowi", "żelkowi", "chochliki", "żelki", "chochlików", "żelków", "chochlikom", "żelkom",
            "skała", "beza", "skały", "bezy", "skale", "bezie", "skałę", "bezę", "skałą", "bezą", "skarbiec", "słój", "skarbca", "słoja", "skarbcu", "słoju", "skarbce", "słoje", "skarbców", "słojów",
            "legowisko", "łóżko", "legowiska", "łóżka", "legowisku", "łóżku", "legowisk", "łóżek", "legowiskach", "łóżkach",
            "wylęgarnia", "piekarnia", "wylęgarni", "piekarni", "wylęgarnię", "piekarnię", "wylęgarnie", "piekarnie",
            "sala treningowa", "zjeżdżalnia", "sali treningowej", "zjeżdżalni", "posterunek", "leżak", "posterunku", "leżaku", "posterunki", "leżaki", "posterunków", "leżaków",
            "więzienie", "przedszkole", "więzienia", "przedszkola", "więzieniu", "przedszkolu", "więzień", "przedszkolak", "więźnia", "przedszkolaka", "więźniowie", "przedszkolaki", "więźniów", "przedszkolaków",
            "jeniec", "przedszkolak", "jeńca", "przedszkolaka", "jeńców", "przedszkolaków", "okup", "prezent", "okupu", "prezentu", "celi", "sali",
            "dowódca", "szef", "dowódcy", "szefowie", "dowódcą", "szefem", "dowódców", "szefów", "dowódczyni", "szefowa", "dowódca, który przekupuje", "szef z lizakami",
            "biło dalej", "stało dalej", "armia", "ekipa", "obrażeń", "kęsów", "ranią mocniej", "łaskoczą mocniej", "pułapki ogniowe", "popcornice",
            "Skrybowie opanowali nowy temat", "Mądrosówki rozszyfrowały przepis", "zniszczyli", "zjedli", "zniszcz", "zjedz", "ucieka z łupem", "ucieka z pełnymi policzkami",
            "rusza do ataku", "idzie z wizytą i widelcem", "atak rywala został odparty", "sąsiad wraca do domu najedzony", "jednej wojnie", "jednej bitwie na poduszki",
            "zanim pęknie serce", "zanim skończy się ciasto", "któreś z serc musi pęknąć", "któreś z ciast musi zniknąć",
            "lawa", "gorąca czekolada", "lawy", "gorącej czekolady", "lawą", "gorącą czekoladą", "granit", "nugat", "granitu", "nugatu", "granicie", "nugacie",
            "pułapki", "łaskotki", "pułapek", "łaskotek", "pułapkę", "łaskotkę", "pułapka", "łaskotka", "śmierć", "powrót do domu na kolację",
            "zabij go", "połaskocz go", "zabici", "nakarmieni", "pokonaj", "nakarm", "rozpraw się z dowództwem", "poczęstuj szefa",
            "Wielki Marszałek", "Król Łakomczuch", "Wielkiego Marszałka", "Króla Łakomczucha", "Marszałka", "Króla Łakomczucha", "Marszałek", "Król Łakomczuch",
            "Pierwsza krew", "Pierwsza babeczka", "nie wyszła już z lochu", "zjada ją do ostatniego okruszka", "nie wyszedł już z lochu", "zjada ją do ostatniego okruszka",
            "poległa, broniąc twierdzy", "zasnęła, pilnując zamku", "poległ, broniąc twierdzy", "zasnął, pilnując zamku",
            "W tych komnatach poległ dowódca wyprawy", "Do syta najadł się tu szef wyprawy", "W walce poległ", "W samym środku łaskotek zasnął",
            "rywal", "sąsiad", "rywala", "sąsiada", "rywalowi", "sąsiadowi", "odstępca", "ekspodjadacz",
            "skorupiaka", "biedrobułki", "skorupiaków", "biedrobułek", "skorupiaki", "biedrobułki", "komara", "bzyka", "komarów", "bzyków", "osiłka", "misia", "osiłków", "misiów", "osiłki", "misie",
            "skryby", "mądrosówki", "skrybów", "mądrosówek", "skrybę", "mądrosówkę", "skrybowie", "mądrosówki", "majstra", "bobra", "majstrów", "bobrów", "kostnika", "laskoludka", "kostników", "laskoludków",
            "smoczątka", "watosmoka", "smoczątek", "watosmoków", "upiora", "bezuszka", "upiorów", "bezuszków", "odstępcy", "ekspodjadacza", "odstępców", "ekspodjadaczy");

        static readonly Regex Grim = new Regex(@"(?<!\p{L})(" + string.Join("|", ByLength(Words.Keys)) + @")(?!\p{L})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static Dictionary<string, string> Pairs(params string[] words)
        {
            var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i + 1 < words.Length; i += 2) pairs[words[i]] = words[i + 1];
            return pairs;
        }

        /// <summary>Longest first, or "gold" would never let "High Marshal's gold" be found.</summary>
        static List<string> ByLength(IEnumerable<string> keys)
        {
            var list = new List<string>();
            foreach (string key in keys) list.Add(Regex.Escape(key));
            list.Sort((a, b) => b.Length.CompareTo(a.Length));
            return list;
        }

        // ---------------------------------------------------------------- whole texts

        static readonly Dictionary<string, (string English, string Polish)> Whole = Texts(
            // The title and the menus
            "Dig deep. Pay well. Leave nobody to tell the tale", "Dig deep. Share the sweets. Never trust a spoon that winks", "Kop w bezie, dziel się cukierkami i nie ufaj łyżce, która mruga",
            "Begin the campaign", "Set off on the big trip", "Wyrusz w wielką podróż",
            "The campaign", "The big trip", "Wielka podróż",
            "Of twelve lands you will cross seven, because the road forks and you choose the way. It always ends at the Marshal's hill.", "You will cross seven lands out of twelve, because the road forks, and once it even spoons. It always ends at the King's hill.", "Z dwunastu krain odwiedzisz siedem, bo droga ma rozwidlenia, a w jednym miejscu nawet rozłyżkowania. Na końcu zawsze czeka górka Króla Łakomczucha.",
            "Out of every land you take one creature and one lasting improvement. Heroes who get away will find you again further on.", "From every land you take one friend and one handy trick. Nibblers who leave hungry will sniff you out again.", "Z każdej zabierzesz jednego przyjaciela i jedną przydatną sztuczkę, a smakosze, którzy wyszli głodni, znajdą Cię dalej po zapachu.",
            "Or a single dungeon: pick a place to dig, then how the land above will treat you.", "Or one kingdom only: pick a place, then decide how hungry the guests should be.", "Możesz też urządzić jedną krainę: wybierz miejsce, a potem zdecyduj, jak bardzo głodni mają być goście.",
            "Left mouse digs, builds, casts and lifts creatures. Right mouse undoes, drops and slaps.", "Left mouse digs, builds, sprinkles and picks up sweeties. Right mouse undoes, puts down and tickles.", "Lewy przycisk myszy kopie, buduje, sypie posypką i podnosi słodziaki. Prawy cofa, odstawia na miejsce i łaskocze.",
            "Back to the dungeon", "Back to the sweets", "Wróć do słodyczy",
            "Dig a new map", "Bake a new map", "Upiecz nową mapę",
            "Rules of a single dungeon", "Rules of a single kingdom", "Zasady pojedynczej krainy",
            "What makes a run harder makes it better known: fame goes into the book of deeds.", "The harder the recipe, the louder the applause. Applause is kept in the book of deeds, between two wafers.", "Im trudniejszy przepis, tym głośniejsze brawa, a brawa przechowujemy w księdze dokonań, wciśnięte między dwa wafelki.",
            "Raids grow for as long as the heart beats. How many will it outlive?", "Teatimes grow for as long as there is cake. How many will it last?", "Podwieczorki robią się coraz większe, dopóki jest ciasto. Na ile go wystarczy?",
            "The world above is yours", "The whole world is full", "Cały świat się najadł",
            "The dungeon is yours", "Hooray, everybody is full!", "Hura, wszyscy najedzeni!",
            "The heart is broken", "The cake is all gone", "Ciasto zjedzone",
            "Seven lands, four commanders, and nobody left up there who would dare to come down.", "Seven lands and four bosses, and every one of them is asleep under a table with a cupcake on their nose.", "Za Tobą siedem krain i czworo szefów, a każde z nich śpi teraz pod stołem z babeczką na nosie.",
            "The very first raid was enough.", "The very first teatime was enough. They even ate the plate.", "Wystarczył pierwszy podwieczorek. Zniknął nawet talerzyk.",
            "The other heart is dust, and there is nobody left down here to share the gold with.", "The neighbour's cake is crumbs, and you have invited them over for yours.", "Z ciasta sąsiada zostały okruszki, więc zaprasza się teraz na Twoje i przynosi własną łyżeczkę.",
            "The mountain belongs to one keeper now, and it is somebody else.", "The neighbour's cake turned out bigger. Yours was braver.", "Ciasto sąsiada okazało się większe, za to Twoje było odważniejsze.",
            "The vault is full, and nobody up there can afford another raid.", "The jar is so full that the lid has gone to live with its aunt.", "Słój jest tak pełny, że pokrywka wyprowadziła się do cioci.",
            "The High Marshal lies dead in your halls, and nobody is left to send another.", "King Gobbler ate a hundred and eleven cupcakes, burped politely and went home by wheelbarrow.", "Król Łakomczuch zjadł sto jedenaście babeczek, grzecznie beknął i wrócił do domu na taczce.",
            "The High Marshal will sleep well tonight.", "King Gobbler ate the last slice and is pretending it was the cat.", "Król Łakomczuch zjadł ostatni kawałek i udaje, że to kot.",
            "Gold banked", "Sweets collected", "Zebrane cukierki",
            "Heroes slain", "Cupcakes handed out", "Rozdane babeczki",
            "Gold stolen", "Sweets nibbled", "Podjedzone cukierki",
            "Creatures lost", "Gone home early", "Poszli do domu",
            "The chronicle of this dungeon", "The diary of this kingdom", "Pamiętnik tej krainy",
            "It was over before there was anything to tell.", "It went by so fast that the pencil was still being sharpened.", "Wszystko potoczyło się tak szybko, że ołówek nie zdążył się nawet zatemperować.",

            // How hard
            "Slothful", "Snoozy", "Śpiący",
            "Rich seams, late raids, frail heroes", "Lots of sweets, and guests who overslept", "Dużo cukierków, a goście zaspali",
            "Wicked", "Peckish", "Łasy",
            "The dungeon as it was meant to be run", "Guests come hungry and on time", "Goście przychodzą punktualnie i z pustym brzuchem",
            "Merciless", "Ravenous", "Wilczy apetyt",
            "Thin seams, and heroes who do not wait", "Few sweets, and guests who brought their own ladles", "Mało cukierków, a goście przynieśli własne chochle",

            // Maps
            "The Hollow", "The Marshmallow", "Piankowa Dziupla",
            "The Drowned Halls", "The Lemonade Lakes", "Morze Lemoniady",
            "The Miser's Dig", "Penny's Pantry", "Spiżarnia Skąpca",
            "Cinder Deep", "The Cocoa Volcano", "Kakaowy Wulkan",
            "Two Thrones", "Two Cakes", "Dwa Torty",
            "The Fortress", "The Gingerbread Castle", "Piernikowy Zamek",
            "This time the castle is theirs. Break the gate, dig under the wall or bridge the flooded hall", "Somebody has baked a whole castle. Go in by the door, nibble through a wall or cross the lemonade", "Ktoś upiekł cały zamek! Można wejść drzwiami, przegryźć się przez ścianę albo przejść po moście nad lemoniadą",
            "Break the bell of the castle", "Eat the bell of the gingerbread castle", "Zjedz dzwon z piernikowego zamku",
            "Castle bell ", "Gingerbread bell ", "Piernikowy dzwon ",
            "The castle stands open. Get your creatures ready, then lead them to the bell with a rally, which costs nothing here.", "The castle door is open. Send for the ice cream van right under the bell, and every sweetie will come running. It is free here.", "Zamek stoi otworem. Zaproś lodziarnię pod sam dzwon, a słodziaki przybiegną tam wszystkie naraz, i to za darmo.",
            "Get into the castle by its gate, under the wall or over the flooded hall. Whoever digs slowly near the walls is not heard.", "Go in by the castle door, nibble through a wall or build a bridge over the lemonade. Munch quietly near the walls, somebody is napping in there.", "Do zamku wejdziesz drzwiami, dziurą wygryzioną w ścianie albo mostem nad lemoniadą. Przy ścianach chrup cichutko, bo w środku ktoś drzemie.",
            "They have heard you digging, and somebody is coming to look", "Somebody in the castle has heard the munching and is coming to look", "W zamku usłyszeli chrupanie i ktoś idzie zobaczyć, kto tak smacznie je",
            "The bell is ringing, and the whole garrison is running to it", "Ding dong! The whole castle is running to the bell in slippers", "Bim-bom! Cały zamek biegnie do dzwonu w samych kapciach",
            "There is the bell of the castle", "There is the gingerbread bell", "Widać już piernikowy dzwon",
            "Those who once got away from you keep the castle: ", "Old friends live in this castle: ", "W zamku mieszkają starzy znajomi: ",
            ", got away from you before", ", has been to tea before", ", stały gość podwieczorków",
            "The bell is broken, and there is nobody left in the castle for it to call.", "The bell is eaten, and the whole castle is asleep with crumbs on its chin.", "Po dzwonie zostały okruszki, a cały zamek śpi z lukrem na brodzie.",
            "The bell of the castle rings on, and tonight it rings for those who kept it.", "The gingerbread bell rings on. It must be time for another helping.", "Piernikowy dzwon dzwoni dalej, więc pora na dokładkę.",
            "A small dig in plain rock, and the best place to learn", "A small, soft place. If you fall over, you bounce", "Mała i miękka kraina, w której kto się przewróci, ten się odbije",
            "Lakes to bridge or to hide behind, and chambers somebody left in a hurry", "Lakes of lemonade. The fish have had enough and moved to the tap", "Jeziora lemoniady. Rybom kręciło w nosie od bąbelków, więc przeniosły się do kranu",
            "No workshop and no guard posts. Fill the vault before it is emptied for you", "No workshop, no deckchairs. Uncle Penny only lends them to snails", "Bez warsztatu i leżaków, bo Wujek Skąpiec pożycza je tylko ślimakom",
            "The largest map: lava, bare granite and a long way to anything", "The largest map. The volcano bubbles with cocoa and says sorry after every burp", "Największa mapa, a w niej wulkan, który bulgocze kakao i po każdym beknięciu przeprasza",
            "Another keeper digs in the same rock, and wants all of it", "A neighbour is baking next door, and says theirs has more cherries", "Obok piecze sąsiad, który opowiada wszystkim, że jego tort ma więcej wisienek",

            // Who lives here
            "Shellback", "Ladybun", "Biedrobułka",
            "Gnat", "Buzzbun", "Bzyk",
            "Brute", "Marshbear", "Miś Pianek",
            "Scribe", "Gingerowl", "Mądrosówka",
            "Tinker", "Baker Beaver", "Bóbr Cukiernik",
            "Boneguard", "Candy Caney", "Laskoludek",
            "Drakeling", "Flossdragon", "Watosmok",
            "Wraith", "Meringhost", "Bezuszek",
            "Turncoat", "Ex-nibbler", "Ekspodjadacz",

            // Who comes for tea
            "Knight", "Sir Forkalot", "Rycerz Widelec",
            "Thief", "Nibble Raccoon", "Szop Podjadacz",
            "Archer", "Pea Flicker", "Pstrykacz Groszku",
            "Priest", "Mister Napkin", "Pan Serwetka",
            "Wizard", "Pudding Wizard", "Czarodziej Budyń",
            "Sapper", "Crumb Hoover", "Odkurzacz Okruszków",
            "The High Marshal", "King Gobbler", "Król Łakomczuch",
            "The Siege Master", "Baron Ladle", "Baron Chochla",
            "The Pale Huntress", "Countess Slurp", "Hrabina Siorb",
            "The Crown Paymaster", "Mister Pocket", "Pan Kieszonka",
            "After the vault. Picks wooden locks, and only fights whoever blocks the way out.", "Wants the sweets. Swears the ones in those cheeks are teeth.", "Idzie po cukierki, a jak ma pełne policzki, to twierdzi, że urosły mu zęby.",
            "After the heart, and nothing else.", "Only wants the cake. All of it. With the candles.", "Interesuje go wyłącznie ciasto, i to całe, razem ze świeczkami.",
            "Shoots from afar. Get somebody close.", "Flicks peas from far away, because peas are not for eating. Get somebody close.", "Pstryka groszkiem z daleka, bo jeść go przecież nie będzie. Trzeba podejść blisko.",
            "Heals the others. Kill first.", "Wipes everybody's chin, and then they are hungry again. Tickle first.", "Wyciera wszystkim brody, a wtedy znowu robią się głodni, więc jego połaskocz najpierw.",
            "Burns whole crowds. Spread out.", "Splashes pudding over whole crowds. Spread out.", "Chlapie budyniem na całe grupy, dlatego lepiej nie stać w kupie.",
            "Takes traps apart and doors down.", "Vacuums up tickle mats, doors, and once a neighbour's hat.", "Wciąga łaskotki i drzwi, a raz wciągnął sąsiadowi kapelusz.",
            "Stands in front and takes the blows.", "Walks in front, because he thinks it is a queue.", "Idzie przodem, bo myśli, że to kolejka po lody.",

            // Rooms and tools
            "Black Heart", "The Big Cake", "Wielkie Ciasto",
            "Treasury", "Sweet jar", "Słój na cukierki",
            "Lair", "Marshmallow bed", "Łóżko z pianki",
            "Hatchery", "Bakery", "Piekarnia",
            "Training room", "Slide", "Zjeżdżalnia",
            "Library", "Recipe library", "Biblioteka przepisów",
            "Workshop", "Icing workshop", "Warsztat lukrowy",
            "Guard post", "Deckchair", "Leżak",
            "Prison", "Nursery", "Przedszkole",
            "Bridge", "Wafer bridge", "Most z wafelka",
            "Hero Gate", "Guest door", "Brama smakoszy",
            "Floor", "Biscuit floor", "Podłoga z herbatnika",
            "Dig", "Spoon", "Łyżka",
            "Mark rock for the imps. Also your hand: left click lifts a creature, right click drops it or slaps it.", "Shows the jellies which meringue to eat up. Also your hand: left click picks a sweetie up, right click puts it down or tickles it.", "Pokazuje żelkom, którą bezę wyjeść. To także Twoja ręka: lewy przycisk podnosi słodziaka, a prawy go odstawia albo łaskocze.",
            "Gold needs somewhere to lie. Every four tiles draw a Drakeling.", "Sweets live here. Every four tiles bring a Flossdragon, who only came to count them. Honest.", "Tu mieszkają cukierki. Na każde cztery pola przylatuje watosmok, który zapewnia, że chce je tylko policzyć.",
            "One creature moves in per tile, and mends its wounds there.", "One sweetie moves in per tile and sleeps off its tummy ache. Biting the pillow is allowed.", "Na każdym polu zamieszka jeden słodziak, który odsypia tu ból brzucha. Poduszkę wolno podgryzać.",
            "Grubs to eat. Hungry creatures turn sour. Draws Shellbacks.", "Fresh buns. A hungry sweetie turns into a sour drop. Draws Ladybuns.", "Świeże bułeczki, bo głodny słodziak robi się kwaśny jak landrynka cytrynowa. Zapach zwabia biedrobułki.",
            "Creatures spend your gold here and come out stronger. Draws Brutes.", "Every ride costs a few sweets and makes a sweetie braver. Draws Marshbears, who get stuck.", "Każdy zjazd kosztuje kilka cukierków i dodaje odwagi. Przyciąga misie, które regularnie się w niej klinują.",
            "Where the locked tools are worked out. Draws Scribes.", "Gingerowls look up the locked tools here. They also lick the pages, so hurry.", "Mądrosówki wyszukują tu przepisy na zablokowane narzędzia, a przy okazji oblizują kartki, więc lepiej się pospieszyć.",
            "Makes the crates that doors and traps are built from. Draws Tinkers.", "Beavers glue boxes together with icing here. Now and then they glue a beaver too.", "Bobry sklejają tu lukrem pudełka na drzwi i łaskotki, a czasem niechcący przyklejają też bobra.",
            "Creatures stand watch here, so put it where heroes have to pass. Draws Boneguards.", "Sweeties keep watch lying down, so put it where nibblers walk. Draws Candy Caneys.", "Słodziaki pełnią tu wartę na leżąco, więc ustaw go tam, gdzie chodzą smakosze. Laskoludki przynoszą własne okulary przeciwsłoneczne.",
            "Beaten heroes end up here, one to a tile, and one tile stays free for the jailer. Ransom them with the selling tool, or have them talked round. Their friends will come for them.", "Nibblers who ate too much play here, one to a tile, with one tile kept for the teacher. Send them home for a present, or teach them to share. Friends will come to collect them.", "Objedzeni smakosze bawią się tu klockami, po jednym na pole, a jedno pole zostaje dla pani przedszkolanki. Można odesłać ich do domu w zamian za prezent albo nauczyć dzielić się cukierkami, zanim koledzy przyjdą ich odebrać.",
            "Planks over water, starting from the bank. A lake left alone keeps heroes out, and a bridge cannot be taken back.", "Wafers over lemonade, starting from the bank. Once down it stays, because it goes soggy and sentimental.", "Wafelek przez lemoniadę, budowany od brzegu. Raz położony zostaje na zawsze, bo nasiąka i robi się sentymentalny.",
            "Tears out a room tile, a door or a trap for half of what it cost. Sends a captive home for a ransom.", "Eats a room tile, a door or a tickle mat and gives back half the sweets. Sends a toddler home for a present.", "Zjada pole komnaty, drzwi albo łaskotkę i oddaje połowę cukierków, a przedszkolaka odsyła do domu w zamian za prezent.",
            "Wooden door", "Biscuit door", "Drzwi z herbatnika",
            "Holds heroes up in a corridor. Thieves pick the lock.", "Holds nibblers up while they argue who licks it first. Raccoons have a key.", "Zatrzymują smakoszy, którzy kłócą się, kto poliże pierwszy. Szopy mają do nich klucz.",
            "Iron door", "Toffee door", "Drzwi z krówki",
            "Three times as stubborn, with no lock to pick. Only a sapper gets through quickly.", "Three times as sticky. Everybody gets their teeth stuck, except the Crumb Hoover, who has none.", "Trzy razy bardziej ciągnące, więc każdemu kleją się na nich zęby. Radzi sobie tylko odkurzacz, bo zębów nie ma.",
            "Spike trap", "Tickle mat", "Mata łaskotka",
            "Hurts whoever steps on it, five times over, and then wants a fresh crate.", "Tickles whoever steps on it. After five times it gets the giggles itself and wants a fresh box.", "Łaskocze każdego, kto na nią wejdzie, a po pięciu razach sama dostaje chichotu i potrzebuje nowego pudełka.",
            "Fire trap", "Popcorn mine", "Popcornica",
            "Burns everybody close by at once. Best where they bunch up behind a door.", "Goes pop and buries everybody nearby in popcorn. Best in front of a door.", "Robi puf i zasypuje popcornem wszystkich w pobliżu, dlatego najlepiej działa przed drzwiami.",
            "Lightning", "Sprinkle storm", "Deszcz posypki",
            "Burns every hero near the spot.", "Sprinkles rain on every nibbler nearby. They get it out of their ears until Thursday.", "Sypie na smakoszy w pobliżu tyle posypki, że do czwartku wytrząsają ją z uszu.",
            "Heal", "Kiss it better", "Buziak",
            "Closes the wounds of every creature near the spot.", "A kiss on every bump nearby. Science cannot explain it.", "Buziak na wszystkie siniaki w pobliżu. Nauka nie wie, dlaczego to działa.",
            "Rally", "Ice cream van", "Lodziarnia",
            "Plants a banner, and your creatures leave what they are doing and gather there.", "Somebody shouts \"ice cream!\" and every sweetie drops everything and runs there.", "Ktoś woła „lody!”, więc wszystkie słodziaki rzucają swoje zajęcia i biegną w to miejsce.",
            "Possess", "Pretend", "Zabawa w udawanie",
            "Climb into a creature to fight or an imp to dig, half as hard again. It costs 2 gold a second, and nobody gives orders while you are gone.", "Pretend you are a sweetie, or a jelly with a spoon. It costs 2 sweets a second, and meanwhile nobody minds the shop.", "Możesz poudawać słodziaka albo żelka z łyżką i być o połowę silniejszy. Kosztuje to 2 cukierki na sekundę, a w tym czasie nikt nie pilnuje kuchni.",
            "Summon imp", "New jelly", "Nowy żelek",
            "One more pair of hands. Each costs more than the last.", "One more jelly with a spoon. Each costs more, because they talk to each other.", "Jeszcze jeden żelek z łyżką. Każdy następny jest droższy, bo rozmawiają ze sobą o pieniądzach.",

            // The first steps
            "Hold the left button and drag over the rock. Your imps will dig out whatever you mark, and rock that glitters has gold in it.", "Hold the left button and drag over the meringue. The jellies will spoon out whatever you mark. If it glitters, there are sweets inside.", "Przytrzymaj lewy przycisk myszy i przeciągnij po bezie, a żelki wyjedzą łyżkami wszystko, co zaznaczysz. Tam, gdzie się skrzy, siedzą cukierki.",
            "Somewhere for the gold", "A home for the sweets", "Domek dla cukierków",
            "Press 2 and paint a treasury on open floor, three tiles or more. Imps carry gold there, and with no room for it the gold stays where it fell.", "Press 2 and build a jar on the floor, three tiles or more. Without it the sweets lie about, and somebody always steps on the sticky one.", "Naciśnij 2 i ustaw na podłodze słój, co najmniej trzy pola. Bez niego cukierki leżą na ziemi i ktoś zawsze wdepnie w ten najbardziej lepki.",
            "Press 3 and paint a lair. Every creature wants a tile of its own before it will move in, and only sleep closes its wounds.", "Press 3 and make beds. Every sweetie wants its own, because all of them say it is the others who snore.", "Naciśnij 3 i pościel łóżka. Każdy słodziak chce mieć własne, bo każdy twierdzi, że to ci inni chrapią.",
            "Press 4 for a hatchery. Hungry creatures turn sour, and sour creatures leave. A big hatchery also draws Shellbacks.", "Press 4 for a bakery. A hungry sweetie sulks so hard that milk goes sour next door. Ladybuns come for the smell.", "Pod 4 czeka piekarnia. Głodny słodziak dąsa się tak mocno, że u sąsiadów kwaśnieje mleko, a zapach bułek sprowadza biedrobułki.",
            "The portal", "The round door", "Okrągłe drzwi",
            "Your creatures come through a portal somewhere in the rock. The map in the corner shows roughly where it is, so dig towards it.", "Sweeties come through a round door hidden in the meringue. The map in the corner shows roughly where, so spoon your way there.", "Słodziaki przychodzą przez okrągłe drzwi ukryte gdzieś w bezie. Mapa w rogu ekranu pokazuje z grubsza, gdzie ich szukać, więc wyjadaj drogę w tamtą stronę.",
            "Press 6 for a library. Every tile of it can bring a Scribe, and Scribes work out the tools that are still dark in the bar below.", "Press 6 for a recipe library. It brings Gingerowls, who work out the dark tools below and only sometimes hoot at the full stops.", "Naciśnij 6 i zbuduj bibliotekę przepisów. Przylecą do niej mądrosówki, które rozszyfrują ciemne narzędzia z paska i tylko czasem pohukują na przecinki.",
            "Choose what to learn", "Pick a recipe", "Wybierz przepis",
            "Click any dark tool to have it studied next. Lightning is quick relief, a workshop gives you doors and traps, and training makes few creatures worth many.", "Click any dark tool and the owls will read about it next. The sprinkle storm works fastest and gets everywhere, even into the soup.", "Kliknij ciemne narzędzie, żeby sowy przeczytały o nim najpierw. Deszcz posypki działa najszybciej i wchodzi wszędzie, nawet do zupy.",
            "Hold the line", "Guests are coming", "Idą goście",
            "Raids come through the hero gate, and the faces over the map tell you who is next. Left click lifts a creature and right click drops it, so put them where the heroes are.", "Hungry nibblers come through the guest door, and the faces over the map show who is next. Pick sweeties up with the left button and put them down with the right, right next to the guests.", "Przez bramę wchodzą głodni smakosze, a buzie nad mapą pokazują, kto będzie następny. Podnoś słodziaki lewym przyciskiem i odstawiaj prawym tuż obok gości, żeby mogły ich wyłaskotać.",
            "The rest is yours", "You know everything now", "Umiesz już wszystko",
            "Keep gold by for payday, which comes round sooner than it seems. And what wins this dungeon: ", "Nobody knows more about sweets than you, except one snail, and he is not telling. Your task here: ", "O słodyczach wiesz już więcej niż wszyscy, może poza jednym ślimakiem, ale on nic nie mówi. Twoje zadanie w tej krainie: ",
            "No more advice", "I know, I know", "Wiem, wiem",

            // What happens
            "no wages due", "nobody wants pay", "nikt nie chce zapłaty",
            "g in ", " sweets in ", " cukierków za ",
            "Your imps have dropped their work to defend the heart", "The jellies are guarding the cake with their spoons", "Żelki rzuciły robotę i bronią ciasta łyżkami",
            "The gate is still sealed", "The guests have not found the doorbell", "Goście nie znaleźli jeszcze dzwonka",
            "They storm in ", "Cake race in ", "Wyścig do ciasta za ",
            "The commander is here", "The boss is at the table", "Szef siedzi już przy stole",
            "Gold ", "Sweets ", "Cukierki ",
            "Heroes slain ", "Cupcakes ", "Babeczki ",
            "Champions ", "Brave ones ", "Zuchy ",
            "Nobody will carry the heart past a hero. Clear the way.", "Nobody carries a cake past somebody with a fork. Clear the way.", "Nikt nie przeniesie ciasta obok kogoś z widelcem, więc najpierw trzeba oczyścić drogę.",
            "They are after the heart and not the gold. Put creatures between them and it.", "They want the cake, not the sweets. Put sweeties in the way.", "Cukierki ich nie obchodzą, bo idą prosto po ciasto, więc zagródź im drogę słodziakami.",
            "Heroes are after your vault. Drop creatures in their way.", "Nibblers are after your jar. Put sweeties in their way and let the tickling begin.", "Smakosze idą do słoja, więc postaw kilka słodziaków na ich drodze i niech zaczną się łaskotki.",
            "The vaults are full and gold is staying on the floor. Build a treasury [2].", "The jars are full and sweets are rolling under the furniture. Build another jar [2].", "Słoje są pełne i cukierki turlają się pod meble. Zbuduj kolejne pola słoja [2].",
            "Build a lair [3]. Creatures need a tile each before they will move in.", "Make beds [3]. No bed, no sweetie, and somebody is already waiting in pyjamas.", "Pościel łóżka [3], bo bez nich nikt się nie wprowadzi, a ktoś już stoi pod drzwiami w piżamie.",
            "Nobody has anything to eat. Build a hatchery [4].", "Somebody's tummy just rumbled in three languages. Build a bakery [4].", "Komuś zaburczało w brzuchu w trzech językach, więc pora zbudować piekarnię [4].",
            "Somewhere out there is a portal. The map shows roughly where: dig towards it.", "There is a round door hidden in the meringue. The map shows roughly where: spoon your way there.", "W bezie ukryły się okrągłe drzwi, a mapa pokazuje z grubsza, w którą stronę do nich kopać.",
            "The dark tools have to be worked out first. Build a library [6].", "The dark tools need a recipe first. Build a library [6].", "Do ciemnych narzędzi trzeba najpierw znaleźć przepis, a przepisy mieszkają w bibliotece [6].",
            "You have dug through to a hero gate. House some creatures before they come.", "You have found the guest door. Get some sweeties in before the doorbell rings.", "Brama smakoszy jest już odkopana, więc sprowadź słodziaki, zanim ktoś zadzwoni do drzwi.",
            "They have stopped caring about the gold. Every raid from now on is after the heart.", "They are bored with sweets. From now on every teatime is after the cake.", "Cukierki im się znudziły i od tej pory każdy podwieczorek idzie prosto po ciasto.",
            "Payday. Everybody is content", "Pocket money day. Everybody is content", "Dzień kieszonkowego. Wszyscy są zadowoleni",
            "Payday, and not enough gold to go round", "Pocket money day, and not enough sweets", "Dzień kieszonkowego, a cukierków nie starcza",
            " has come for the heart", " has come for the cake and tied on a bib", " przychodzi po ciasto i zawiązuje śliniak",
            "They are storming the heart", "Everybody is running for the cake", "Wszyscy pędzą do ciasta",
            " is in your prison", " starts nursery today", " od dziś chodzi do przedszkola",
            " has fallen", " goes home with a cupcake", " wraca do domu z babeczką",
            " has fled and will be back", " ran off to brush their teeth, and will be back", " biegnie umyć zęby i jeszcze tu wróci",
            " works for you now", " has learned to share and is staying", " umie się już dzielić i zostaje z Tobą",
            "The heroes have dug their way in", "The nibblers have eaten their way in", "Smakosze wgryźli się do środka",
            "Somebody is digging towards you", "Somebody is munching towards you", "Ktoś wyjada sobie drogę w Twoją stronę",
            "A hero gate. They will come through it", "The guest door. Somebody is wiping their shoes", "Brama smakoszy. Ktoś już wyciera buty",
            "A prisoner, and glad of any company at all", "Somebody lost at hide-and-seek years ago, and stays with you", "Ktoś od lat czekał, aż go znajdą w chowanego, i zostaje z Tobą",
            "A tomb full of gold, and its guards are awake", "A pantry full of sweets, and somebody was napping in it", "Spiżarnia pełna cukierków, a ktoś w niej właśnie drzemał",
            "Burn the letter", "Eat the letter", "Zjedz list",
            "A hoard of gold", "Somebody's secret stash", "Czyjaś tajna skrytka",
            "Asleep", "Asleep, snoring in C major", "Śpi i chrapie w C-dur",
            "Off to bed", "Off to bed, teeth brushed. Mostly", "Idzie spać, zęby umyte. Prawie",
            "After a grub", "Looking for a bun", "Szuka bułeczki",
            "Fighting", "In a tickle fight", "Bierze udział w łaskotkach",
            "Gathering at the banner", "Queueing for ice cream", "Stoi w kolejce po lody",
            "Leaving for good", "Going home to mum", "Wraca do mamy",
            "Not itself", "Is you, only smaller", "To Ty, tylko w mniejszym rozmiarze",
            "In your hand", "Weeeee!", "Iiiiiii!",
            "Training", "Going down the slide again", "Zjeżdża jeszcze jeden raz, ostatni",
            "Studying", "Reading, licking the page", "Czyta i oblizuje kartkę",
            "Making crates", "Gluing boxes with icing", "Skleja pudełka lukrem",
            "Talking to the captives", "Teaching them to share", "Uczy dzielić się cukierkami",
            "Standing watch", "Keeping watch, one eye closed", "Pilnuje z zamkniętym jednym okiem",
            "Wandering about", "Looking for the other sock", "Szuka drugiej skarpetki",
            "On the way to work", "Off to work, humming", "Idzie do pracy i nuci pod nosem",
            "killed", "went home for supper", "powrót do domu na kolację",
            "unpaid", "no pocket money", "brak kieszonkowego",
            "nothing to eat", "a rumbling tummy", "burczenie w brzuchu",
            "had enough", "misses mum", "tęsknota za mamą",
            "Went unpaid", "A day without pocket money", "Dzień bez kieszonkowego",
            "nothing to sell here", "nothing to eat up here", "nie ma tu nic do zjedzenia",
            "cannot see into the dark", "the fluff is in the way", "wata zasłania widok",
            "needs dug-out floor", "somebody has to eat the meringue first", "tu trzeba najpierw wyjeść bezę",
            "still recovering", "out of breath", "czar musi złapać oddech",
            "the crew is as large as it gets", "no more jellies will fit in the bag", "więcej żelków nie zmieści się w paczce",
            "portal is still sealed in rock — dig your way to it", "the round door is still stuck in the meringue, spoon your way to it", "okrągłe drzwi tkwią w bezie, trzeba się do nich dokopać",

            // Little events
            "A travelling merchant", "A snail with a suitcase", "Ślimak z walizką",
            "He asks no questions, and would rather you asked none either.", "He set off on Monday from the next room and is very proud of himself.", "Wyruszył w poniedziałek z pokoju obok i jest z siebie bardzo dumny.",
            "A letter from the surface", "A letter with jam on it", "List z plamą dżemu",
            "The roof is groaning", "The ceiling is rumbling", "Sufitowi burczy w brzuchu",
            "Somebody is looking for work", "Somebody is looking for a job", "Ktoś szuka pracy i kapcia",
            "Brave: hits harder, takes offence sooner", "Brave: tickles harder, sulks sooner", "Zuch: łaskocze mocniej, ale szybciej się obraża",
            "Greedy: hits harder, wants half as much gold again", "Greedy: tickles harder, wants more pocket money", "Chciwiec: łaskocze mocniej, ale chce większego kieszonkowego",
            "Glutton: tougher, and always at the grubs", "Glutton: tougher, and always at the buns", "Żarłok: wytrzymalszy, lecz wiecznie zajęty bułką",
            "Diligent: works fast, easily broken", "Diligent: works fast, needs a cuddle often", "Pracuś: robota pali mu się w rękach, ale często trzeba go przytulić",
            "Lazy: tires quickly, mends quickly", "Lazy: naps like a champion", "Leń: mistrz świata w drzemkach",
            "Patient: slow to take offence", "Patient: once waited for a cake to bake itself", "Stoik: czekał kiedyś, aż ciasto upiecze się samo",

            // The lands
            "The First Dig", "The First Spoonful", "Pierwsza Łyżeczka",
            "A small dig in quiet rock. Find the portal, make beds and see that word gets round: a keeper with a garrison is a keeper to be reckoned with.", "A small land, so quiet that you can hear the biscuits thinking. Find the round door, make beds and wait for the first guests in pyjamas.", "Mała kraina, w której jest tak cicho, że słychać myśli herbatników. Wystarczy odnaleźć okrągłe drzwi i pościelić łóżka, a pierwsi mieszkańcy przyjdą sami, od razu w piżamach.",
            "The Barren Vein", "The Empty Biscuit Tin", "Puste Pudełko po Ciastkach",
            "Somebody has already had everything out of this rock. What gold there is lies in a few forgotten hoards, and the rest comes in through the gate, in the pockets of heroes.", "Somebody has eaten all the sweets here and left a note saying it was not them. The guests still have some in their pockets, though.", "Ktoś wyjadł stąd wszystkie cukierki i zostawił karteczkę, że to nie on. Zostało kilka tajnych skrytek, a resztę smakosze przynoszą w kieszeniach.",
            "The Lightless Shaft", "The Under-the-Bed", "Kraina Pod Łóżkiem",
            "Torches die in this air. Creatures only notice what walks right past them or into the light of a guard post, and every chamber you break into is heard all the way to the surface.", "It is dark here, and full of lost socks. Sweeties only see who bumps into them, and every room you open squeaks so loudly that guests wake up.", "Ciemno tu i pełno zgubionych skarpetek, więc słodziaki zauważają dopiero tego, kto na nie wpadnie. Do tego każda otwierana komnata skrzypi tak głośno, że budzi gości.",
            "The Besieged Hall", "The Surprise Party", "Przyjęcie Niespodzianka",
            "The heroes were here first. The gate stands open from the first minute, and raids follow one another without a pause.", "The guests came before the hosts did. They have already tried on your slippers, and more keep ringing the bell.", "Goście przyszli przed gospodarzem i zdążyli już przymierzyć Twoje kapcie, a dzwonek do drzwi nie milknie ani na chwilę.",
            "The Granite March", "The Nougat Mountains", "Nugatowe Góry",
            "The Siege Master does not look for corridors and digs straight for the heart. Only granite and water stop the pick, and this land has granite to spare.", "Baron Ladle never uses doors, because doors are for people without ladles. Only nougat and lemonade stop him.", "Baron Chochla nie używa drzwi, bo drzwi są dla tych, co nie mają chochli. Zatrzymuje go tylko nugat i lemoniada, a nugatu tutaj nie brakuje.",
            "The Restless Heart", "The Cake on Wheels", "Ciasto na Kółkach",
            "This chamber will not hold. Dig a way to the new one and send the heart along it, knowing that every hero up there will come running once it sets out.", "The table here wobbles, so the cake is moving house. Clear the way, and mind that everybody runs after a cake that is going somewhere.", "Tutejszy stół się chwieje, więc ciasto musi się przeprowadzić. Trzeba przekopać mu drogę i pamiętać, że za jadącym ciastem biegną wszyscy.",
            "The Pale Fen", "The Slurping Marsh", "Siorbiące Mokradła",
            "The Huntress shoots from further off than anybody and leaps away from whoever gets close. Between the lakes there are narrow places where she has nowhere to leap.", "Countess Slurp has the longest straw in the world and hops away from whoever comes near. Between the lakes she runs out of room to hop.", "Hrabina Siorb ma najdłuższą słomkę na świecie i odskakuje, kiedy ktoś podejdzie. Między jeziorami są jednak przesmyki, w których nie ma dokąd skakać.",
            "The Silent Portal", "The Lost Doorbell", "Zgubiony Dzwonek",
            "Nobody comes to this place of their own will. Whoever you brought is all you have, apart from the prisoners walled up in the ruins.", "The doorbell is lost, so nobody new will come. There are only the friends you brought and a few champions of hide-and-seek.", "Dzwonek się zgubił, więc nikt nowy nie przyjdzie. Zostaje Ci załoga, z którą tu wchodzisz, oraz kilkoro mistrzów zabawy w chowanego, których nikt dotąd nie znalazł.",
            "The Drowned Stair", "The Soggy Cookbook", "Rozmokła Książka Kucharska",
            "The water keeps heroes away longer than usual, but the books here are soaked through and slow to read. Work out everything there is to know before they find a way across.", "The recipes fell into the lemonade and now they fizz when you read them. Learn them all before the guests borrow a dinghy.", "Przepisy wpadły do lemoniady i teraz musują przy czytaniu, więc idzie to powoli. Trzeba poznać wszystkie, zanim goście pożyczą ponton.",
            "The Crown Mint", "Mister Pocket's Shop", "Sklepik Pana Kieszonki",
            "Creatures here want paying twice as often, and the Paymaster is waiting for the day you are short. Whoever has a grudge will take the Crown's money and leave.", "Everybody here wants pocket money twice as often, and Mister Pocket lures the sulky ones away with lollipops the size of a wheel.", "Wszyscy chcą tu kieszonkowego dwa razy częściej, a Pan Kieszonka tylko czeka, żeby podkupić obrażonych lizakiem wielkości koła od roweru.",
            "The Ash Arena", "The Cocoa Arena", "Kakaowa Arena",
            "There is room for five creatures between the lava lakes and not one more. Since numbers will not do it, those five have to become something.", "Only five sweeties fit between the lakes of hot chocolate, and they have already counted twice. So those five had better be brave.", "Między jeziorami gorącej czekolady mieści się pięć słodziaków, policzonych już dwa razy. Skoro nie będzie ich więcej, ta piątka musi zostać prawdziwymi zuchami.",
            "Under the Marshal's Hill", "King Gobbler's Tummy Hill", "Górka Króla Łakomczucha",
            "Everybody who ever got away from you meets here. The other commanders lead raids of their own first, and then the High Marshal comes down in person.", "Everybody who ever left hungry meets here. The other bosses come first with their own spoons, and then the King comes down in person, in a bib.", "Tutaj spotykają się wszyscy, którzy kiedykolwiek wyszli głodni. Najpierw przyjdą pozostali szefowie z własnymi łyżkami, a na końcu zejdzie sam Król w śliniaku.",
            "Slow, and stopped by granite and water.", "Slow, and cannot get a ladle through nougat or lemonade.", "Porusza się powoli, a nugat i lemoniada zatrzymują jego chochlę na dobre.",
            "Can only buy creatures who are unpaid, angry or greedy.", "Can only lure away sweeties who are sulky or have no pocket money.", "Podkupi tylko słodziaki chciwe, obrażone albo bez kieszonkowego.",

            // Trips up the hill
            "The farm", "Grandma's orchard", "Sad babci",
            "Fat grubs in the compost and a purse under the mattress", "Buns cooling on the windowsill and a tin of sweets under the bed", "Na parapecie stygną bułeczki, a pod łóżkiem stoi puszka z cukierkami",
            "a little gold, and grubs", "a few sweets, and buns", "trochę cukierków i bułeczki",
            "The convoy", "The ice cream van", "Lodziarnia na kółkach",
            "A wagon of coin on a good road, going as fast as the horses will", "It plays its tune and drives off just when you have found your purse", "Gra swoją melodyjkę i odjeżdża akurat wtedy, gdy znajdziesz portmonetkę",
            "a lot of gold", "a whole lot of sweets", "całe mnóstwo cukierków",
            "The forge", "The waffle works", "Gofrownia",
            "Parts by the crate, and smiths who know how to swing a hammer", "Waffles by the crate, and cooks who guard the biggest iron in the world", "Gofry leżą tu całymi skrzyniami, a kucharze pilnują największej gofrownicy świata",
            "The chapel", "The library of recipes", "Biblioteka przepisów",
            "Old scrolls on the shelves, and nobody who still reads them", "Old recipes on the shelves, and a snail who has eaten only half of them", "Na półkach leżą stare przepisy, z których ślimak zjadł dopiero połowę",
            "Wraiths and scribes know what to take", "Meringhosts and Gingerowls know what to take", "Bezuszek i Mądrosówka wiedzą, co stamtąd zabrać",
            "a scroll for the library", "a recipe for the library", "przepis do biblioteki",
            "The watchtower", "The lookout on the hill", "Domek na drzewie",
            "The lists of the next raids hang on the wall, well guarded", "On the wall hangs a list of who is hungry and when", "Na ścianie wisi lista, kto i kiedy będzie głodny",
            "Pennant", "Sour flag", "Kwaśna flaga",
            "Bell", "Jelly bell", "Galaretkowy dzwon",
            "Statue", "Gingerbread man", "Piernikowy ludek",
            "Lantern", "Lollipop lamp", "Lizakowa lampka",
            "Fountain", "Chocolate fountain", "Czekoladowa fontanna",
            "Outings", "Trips", "Wycieczki",
            "Up into the world", "A trip up the hill", "Wycieczka na górę",
            "Setting out", "Off we go", "W drogę",
            "Call them back", "Call them home", "Zawołaj do domu",
            "Home again", "Home again", "Powrót z wycieczki",
            "Did not come back: ", "Stayed up there for dessert: ", "Na deserze zostali: ",
            "Nobody came back", "Everybody stayed for dessert", "Wszyscy zostali na deserze",
            "Nobody has come back from up there", "Everybody has stayed up there for dessert", "Na górze był deser i zostali tam wszyscy",
            "Easy. A few scratches at worst.", "Easy. A sticky nose at worst.", "Łatwo. W najgorszym razie skończy się na lepkich nosach.",
            "Risky. Somebody may not come back.", "Risky. Somebody may stay for dessert.", "Ryzykownie. Ktoś może zostać tam na deserze.",
            "Madness. They will most likely lose, and not all will come back.", "Madness. They will most likely eat too much, and not all will come back.", "Szaleństwo. Najpewniej się objedzą i nie wszyscy zechcą wrócić.",
            "Wounded: ", "Tummy aches: ", "Bolące brzuchy: ",
            "grubs: ", "buns: ", "bułeczki: ",
            "wants to go", "is packed already", "już spakowany",
            "The cells", "The naughty corner", "Kącik wyciszenia",
            "One of yours is held here, and they are talking it round", "One of yours is sitting here, and they are bribing it with pudding", "Siedzi tu ktoś z Twojej załogi, a gospodarze przekupują go budyniem",
            "your own creature back", "your own sweetie back", "Twój własny słodziak",
            "Taken prisoner: ", "Has to finish its soup first: ", "Musi najpierw dokończyć zupę: ",
            "taken prisoner", "has to finish its soup", "zupa na górze",
            "Out of the cell and home again: ", "Out of the corner and home again: ", "Z kącika wraca do domu: ",
            "Called back now, they would leave the prisoner behind.", "Called home now, they would leave their friend at the table.", "Jeśli zawołasz ich teraz, przyjaciel zostanie na górze przy stole.",
            "The prisoner is still up there.", "The friend is still sitting at the table.", "Przyjaciel wciąż siedzi na górze przy stole.",
            "Whoever is not got out in time changes sides and comes back with a raid.", "Whoever is not fetched in time gets a spoon and comes back with the hungry guests.", "Kogo nie zabierzesz na czas, ten dostanie łyżkę i wróci tu z głodnymi gośćmi.",
            "In ruins. Raids until it stands again: ", "Eaten bare. Visits until it is full again: ", "Zjedzone do czysta. Odwiedziny do uzupełnienia: ",
            "Rebuilt, and better guarded than before. ", "Full again, and somebody is watching the spoons. ", "Znowu pełno, ale ktoś pilnuje łyżek. ",
            "One of them stayed at home: the farm has nothing left to feed him with", "One of them stayed at home to pick new apples for grandma", "Jest ich o jednego mniej, bo ktoś został pomagać babci w sadzie",
            "They carry off half as much gold, having lost their wagons", "They can take only half as many sweets, having lost the ice cream van", "Zabiorą o połowę mniej cukierków, bo nie mają już lodziarni na kółkach",
            "Their blades are blunt, because the forge is cold", "Their spoons are soft, because nobody bakes waffles", "Mają miękkie łyżki, bo w gofrowni nikt nie piecze",
            "A sapper comes with them, to pay you back for the forge", "Somebody with a big ladle comes along, because of the waffles", "Idzie z nimi ktoś z wielką chochlą, bo pamięta zjedzone gofry",
            "No priest comes with them while the chapel is empty", "Nobody brings mint drops while the library has no recipes", "Nikt nie przyniesie im miętówek, dopóki w bibliotece brakuje przepisów",
            "They want the heart and not the gold, because of the chapel", "They want the cake and not the sweets, because of the recipes", "Za przepisy idą prosto do tortu, a nie po cukierki",
            "They come later, with nobody in the watchtower to show the way", "They come later, with nobody on the hill to show the way", "Przyjdą później, bo z domku na drzewie nikt nie wskaże im drogi",
            "They come sooner: the new watchtower sees further", "They come sooner: the new lookout sees every crumb", "Przyjdą szybciej, bo z nowego domku na drzewie widać każdy okruszek",
            "The next raid will be one short, but somebody of the family will come to settle it.", "The next visit will be one short, but a cousin will come to ask about the buns.", "Na następne odwiedziny zabraknie im jednej osoby, ale któryś kuzyn przyjdzie zapytać o bułeczki.",
            "For three raids the heroes will carry off half as much gold. The next wagon will have an escort.", "For three visits the guests will take half as many sweets. The next van will not come alone.", "Przez trzy wizyty goście zabiorą o połowę mniej cukierków. Następna lodziarnia nie przyjedzie już sama.",
            "For three raids the heroes will strike weaker, but they will send sappers.", "For three visits the guests will have soft spoons, but they will bring big ladles.", "Przez trzy wizyty goście będą mieli miękkie łyżki, za to przyniosą wielkie chochle.",
            "For three raids no priest will come, but the next raid goes for the heart.", "For three visits nobody brings mint drops, but the next one goes for the cake.", "Przez trzy wizyty nikt nie przyniesie miętówek, za to najbliższa ruszy prosto do tortu.",
            "For three raids the heroes will come later. Once the tower is rebuilt they will be quicker than before.", "For three visits the guests will come later. Once the lookout is mended they will be quicker than before.", "Przez trzy wizyty goście będą się spóźniać, a po naprawie domku na drzewie zaczną przychodzić szybciej niż dotąd.",

            // Tricks to take along, burdens and feats
            "A full coffer", "A full pocket", "Pełna kieszeń",
            "A heart of stone", "A well-baked cake", "Dobrze wypieczone ciasto",
            "Old books", "Grandma's recipes", "Przepisy babci",
            "Sharp traps", "Extra feathers", "Dodatkowe piórka",
            "Wounds close half as fast again", "Tummy aches pass half as fast again", "Bóle brzucha mijają w łóżkach o połowę szybciej",
            "No torches", "Lights out", "Zgaszone światło",
            "Council of war", "A meeting of spoons", "Narada łyżek",
            "Greedy crew", "Sweet teeth", "Załoga łasuchów",
            "Barren rock", "Plain meringue", "Beza bez niczego",
            "No books", "The snail ate the books", "Ślimak zjadł książki",
            "Keeper", "Chief confectioner", "Szef cukierni",
            "Not a scratch", "Not a crumb", "Ani okruszka",
            "No mercy asked", "Eyes bigger than the stomach", "Oczy większe niż brzuch",
            "A persuasive jailer", "Teacher of the year", "Wychowanie przedszkolne",
            "One throne", "One cake", "Jeden tort",
            "Lord of every dungeon", "Every dessert", "Komplet deserów",
            "The mountain stands", "The meringue stands", "Beza nie do ruszenia");

        static Dictionary<string, (string, string)> Texts(params string[] texts)
        {
            // Case does not matter: a room's name is capitalised one way on its tile and another in the tool bar.
            var whole = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i + 2 < texts.Length; i += 3) whole.Add(texts[i], (texts[i + 1], texts[i + 2]));
            return whole;
        }
    }
}
