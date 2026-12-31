# Rejestr rozstrzygnięć

data | decyzja | uzasadnienie | jak cofnąć
--- | --- | --- | ---
2026-12-25 | Rysowanie wydzielone z klas logiki do `Assets/Scripts/View/` | reguły gry da się testować bez Unity, a wygląd zmieniać bez ruszania reguł | cofnąć commit z nową grafiką
2026-12-25 | Światło pochodni liczone na CPU do tekstury zamiast świateł Unity | dziesiątki pochodni bez kosztu w WebGL | zastąpić `DungeonLight` światłami URP
2026-12-25 | HUD tylko na TextMeshPro, bez wersji zapasowych | zasoby TMP są w repo, więc zapas nigdy się nie włączał | przywrócić stary `GameHud.cs` z historii
2026-12-25 | Interfejs zostaje po angielsku | taki był dotąd | przetłumaczyć napisy w `GameHud.cs`, `GameMenu.cs`, `RunSettings.cs`
2026-12-25 | Muchy i trolle leczą się w legowisku | brak wartości `HealPerSecond` sprawiał, że zasypiały na zawsze | usunąć `HealPerSecond` w `CreatureCatalog.cs`
2026-12-25 | Zaznaczanie w nieodkrytym terenie przyjmuje też pozorne znaczniki nad jaskiniami | odmowa zdradzałaby, gdzie jest portal i brama | usunąć `SetFalseMark` z `Exploration.cs`
2026-12-25 | Build WebGL z Brotli i rozpakowywaniem po stronie strony | działa na każdym hostingu bez ustawiania nagłówków | `decompressionFallback` i `compressionFormat` w `ProjectAutoSetup.cs`
2026-12-25 | Ikony mają wariant shadera `DK_STUDIO` bez cieni | w WebGL rysowały się puste | usunąć wariant z `DKCommon.hlsl` i `Icons.cs`
2026-12-25 | `run.sh` uruchamia `run.ps1`, zaślepki edytora Unity usunięte | jeden zestaw testów zamiast dwóch, zaślepek nic nie używało | przywrócić z historii gita
2026-12-25 | Gra nazywa się „Grimburrow”, a bohater finału „High Marshal” | stare nazwy należą do EA; w wyszukiwarce nie było gry o tej nazwie, znak towarowy niesprawdzony, nazwę potwierdził Karol | `GameTitle` w `GameMenu.cs`, `productName` w `BuildWebGL.cs`, nazwy w `HeroCatalog.cs`
2026-12-25 | Wypłata co 90 s zamiast 60 s, a trening nie rusza pieniędzy odłożonych na wypłatę | przy nowych kosztach bankrutowała każda strategia robota | `PaydayInterval` w `GameBootstrap.cs`, `TrainingJob` w `Jobs.cs`
2026-12-25 | Dziesięć najazdów przed finałem, partia ok. 30 minut | plan zakłada 30–45 minut na mapę | `WavesBeforeLord` w `GameBootstrap.cs`
2026-12-25 | Stwory przychodzą do konkretnych pokoi, a nie po kolei | skład załogi ma być wyborem gracza | `NextKind` w `CreatureManager.cs`
2026-12-25 | Biblioteka bez wskazania bada tematy po kolei | nikt nie traci czasu, zanim znajdzie wybór | `Study` w `Research.cs`
2026-12-25 | Samouczek jest w grze przy pierwszej mapie, a nie osobną mapą | kroki czekają na skutek, więc nic nie blokują; pominięcie jednym przyciskiem | usunąć `Tutorial.cs` i jego linię w `GameBootstrap.cs`
2026-12-25 | Sprawdzian „sam tłum przegrywa” liczy trzy mapy zamiast jednej | wynik jednej mapy bywał przypadkiem | `BalanceChecks` w `RobotPlayer.cs`
2026-12-25 | Klejnoty zostają przy `GemHardness` 3 mimo uwagi z recenzji | przy 6 rozsądne strategie wygrywały 1–3 mapy z 3, przy 3 wygrywają wszystkie | `GemHardness` w `GridManager.cs`
2026-12-25 | Złodziej z łupem dalej bije się z tym, kto zagradza mu wyjście | bez tego sam tłum stworów wygrywał 2 mapy z 3; poprawiony jest opis na karcie | warunek w `TickEscaping` w `HeroAI.cs`
2026-12-25 | Gra ma wersję polską i angielską, wybieraną na ekranie tytułowym (zastępuje „Interfejs zostaje po angielsku”) | Karol poprosił o polską wersję, a angielska przyda się przy publikacji | `LoadLanguage` w `RunSettings.cs`
2026-12-25 | Domyślny język bierze się z przeglądarki lub systemu | gracz od razu widzi swój język | `LoadLanguage` w `RunSettings.cs`
2026-12-25 | Zmiana języka tylko na ekranie tytułowym | scena wczytuje się wtedy od nowa, więc nic nie zostaje w połowie przetłumaczone | przycisk w `ShowTitle` w `GameMenu.cs`
2026-12-25 | Linia diagnostyczna pod F1 i log zostają po angielsku | to dane dla autora, nie dla gracza | `Refresh` w `GameHud.cs`
2026-12-25 | Zapis leży w pamięci przeglądarki (`PlayerPrefs`), jeden automatyczny i jeden ręczny | działa bez serwera i bez konta; więcej miejsc na zapis nic dziś nie daje | `SaveGame.cs`
2026-12-25 | Zapis automatyczny znika po końcu gry | cofanie przegranej o dwie minuty odbierałoby jej znaczenie; ręczny zostaje | `Autosave.cs`
2026-12-25 | Zdarzenie rozstrzyga się samo po 40 sekundach darmową opcją | gra się nie zatrzymuje, a brak decyzji też jest decyzją | `Incidents.cs`
2026-12-25 | Mostu nie da się rozebrać | inaczej zdejmowany most byłby darmową bramą nie do przejścia | wpis `Bridge` w `RoomCatalog.cs`
2026-12-25 | Bohaterowie odcięci zawałem atakują serce, a ci na zewnątrz przekopują się po 45 sekundach | bez tego jeden zawał kończył najazdy na zawsze | `SecondsToDigThrough` w `HeroManager.cs`
2026-12-25 | Grobowiec otwarty przed pierwszym najazdem jest zwykłym skarbem, a potem jego strażnicy rosną z najazdami | z zewnątrz nie da się go poznać, a otwarcie na początku kończyło grę | `OpenAll` w `Discoveries.cs`, `Wake` w `HeroManager.cs`
2026-12-25 | Na Wyrobisku Skąpca bohaterowie sami przekopują się po 6 minutach | bez tego wystarczyło nie otwierać bramy i uzbierać złoto | `DigInAfter` w `MapPlan.cs`
2026-12-25 | Znaleziony pokój sprzedaje się za zero | sprzedaż gotowej komnaty dawała więcej niż pilnowany grobowiec | `Inherited` w `RoomManager.cs`
2026-12-25 | Wyrobisko Skąpca można wygrać złotem | mapa ma mieć własny cel, a nie tylko inny układ | `MapCatalog.Make` w `MapPlan.cs`
2026-12-25 | Kampania ma jeden zapis (`dk.campaign`) i osobny autozapis krainy | pojedyncza mapa zagrana w przerwie nie może kasować postępu krainy | `SaveGame.AutoSlot`
2026-12-25 | Droga przez kampanię to 7 z 12 krain, a wygranej krainy nie da się powtórzyć | jedno przejście ma nie pokazywać wszystkiego, a powtórki pozwalałyby zbierać ulepszenia bez końca | `Campaign.CanEnter`
2026-12-25 | Po najazdach danej krainy zaczynają się szturmy na serce | bez nich krainę z celem innym niż walka dało się przeczekać | `Storms` w `Lands.cs`
2026-12-25 | Mistrz Oblężeń woli skałę od podłogi | przy tańszej podłodze w prawdziwej grze nigdy nie kopał | `Floor` i `Rock` w `HeroAI.TryTunnel`
2026-12-25 | W krainie Pod Wzgórzem Marszałka pozostali dowódcy wracają z 40% siły | wszyscy w pełni sił czynili ostatnią krainę nie do przejścia | `BeatenBefore` w `HeroManager.cs`
2026-12-25 | Dowódcy nie da się przekupić listem z powierzchni | 120 sztuk złota zastępowało walkę z nim | `CanBeBetrayed` i `Betray` w `HeroManager.cs`
2026-12-25 | Na ekranie zdobyczy widać 12 najlepszych stworów | więcej się nie mieści, a słabszych i tak nikt nie zabiera | `shown` w `CampaignPages.cs`
2026-12-25 | W Bezsłonecznej Sztolni odkopanie komnaty ściąga szturm | samo kopanie w ciemności nie stawiało przed wyborem | `Loud` w `Lands.cs`
2026-12-25 | Gra jest publikowana na GitHub Pages z gałęzi `gh-pages` | gotowy build nie musi leżeć w historii `main` | wyłączyć Pages w ustawieniach repo i usunąć gałąź
2026-12-25 | Więzienie mieści o jednego jeńca mniej, niż ma pól | strażnik musi mieć gdzie stanąć, inaczej nikt by jeńców nie przekonywał | `Capacity` w `Prison.cs`
2026-12-25 | Przeciągnięcie jeńca wymaga wolnego legowiska, a nie miejsca w limicie portalu | przy pełnym limicie nikt nigdy nie zmieniał strony | `HasWork` w `Prison.cs`
2026-12-25 | Okup to 60 szt. złota za poziom, a sprzedany bohater wraca z najazdem | szybkie złoto ma mieć cenę | `RansomPerLevel` w `Prison.cs`
2026-12-25 | Więzienie nie wymaga badań, a dowódców nie da się uwięzić | pierwszy najazd ma już stawiać przed wyborem, a finał nie może skończyć się w celi | `RoomCatalog.cs`, `TryTake` w `Prison.cs`
2026-12-25 | Wcielenie to narzędzie, a nie zaklęcie z biblioteki | ma być dostępne od pierwszego stwora, a ceną jest 2 szt. złota na sekundę i brak rozkazów | `Possession.cs`
2026-12-25 | Cios zadany z wnętrza stwora jest mocniejszy o połowę | bez premii wcielenie byłoby samą stratą złota i czasu | `Force` w `Possession.cs`
2026-12-25 | Rywal mieszka na piątej mapie, Dwa Trony, a nie w kampanii ani na starych mapach | wyważonych map nie trzeba ruszać, a gracz sam wybiera taką partię | `MapKind.Thrones` w `MapPlan.cs`
2026-12-25 | Rywal zaczyna wojnę po rozejmie: 14, 10 albo 7 minut zależnie od trudności | bez rozejmu atakował w 4. minucie, zanim gracz miał kogokolwiek | `RivalTruce` w `MapPlan.cs`
2026-12-25 | Trudność zmienia liczebność garnizonu rywala (6, 8, 11), a nie jego ceny ani złoto | ma być mocniejszy bez oszukiwania | `RivalGarrison` w `MapPlan.cs`
2026-12-25 | Do końca rozejmu każdy władca kopie tylko na swojej połowie | wcześniejsze spotkanie rozstrzygał przypadek | `Shuns` w `Rival.cs`
2026-12-25 | Rywal od początku wie, gdzie leży serce gracza | inaczej musiałby przekopać całą mapę na ślepo; to jego jedyna przewaga | `Rival.cs`
2026-12-25 | Przy sercu rywala nie można budować ani upuszczać stworów, a piorun nie rani serca | wygrana ma wymagać wyprawy, nie jednego zaklęcia | `Barred` w `EvilHand.cs`, `Spellbook.cs`
2026-12-25 | Stwory obu władców widzą się z 9 pól, a stwory rywala atakują serce tylko na rozkaz | bez tego wojnę zaczynał przypadkowy spacerowicz; stwory gracza biją serce, gdy są blisko, bo to gracz je tam prowadzi | `FeudRange` w `Battlefield.cs`
2026-12-25 | Mapa Dwa Trony ma o 3 punkty procentowe więcej złota w skale | dwóch władców dzieli się jedną mapą i na części ziaren brakowało na wypłaty | `GoldChance` w `MapPlan.cs`
2026-12-25 | Bohater zabity przez stwora rywala liczy się graczowi i może trafić do jego więzienia | rzadki przypadek, a osobne liczenie wymagałoby zmian w kronice bohaterów | `HeroManager.cs`
2026-12-25 | Rywala nie widać i nie słychać w nieodkrytej części mapy, a jego komnaty na mapce mają jeden kolor | odkrywanie ma mieć sens, a ważniejsze jest czyje to niż co to | `HideRival` w `Stagehand.cs`, `Colour` w `MiniMap.cs`
2026-12-25 | Testy wojny z rywalem idą w osobnym procesie obok reszty | razem trwały ponad dwie minuty | `run.ps1`, przełącznik `-War`
2026-12-26 | Tryb bez końca nie ma zwycięstwa i nie działa na mapie Dwa Trony | liczy się, ile najazdów przetrwa serce, a z rywalem jedno z serc i tak musi pęknąć | `CanBeEndless` w `MapPlan.cs`
2026-12-26 | W trybie bez końca co piąty najazd prowadzi dowódca, a po dziesiątym co drugi idzie wprost po serce | sam wzrost liczby bohaterów byłby nudny, a złodzieje złota nigdy nie skończyliby gry | `PlanEndless` w `HeroManager.cs`
2026-12-26 | W trybie bez końca bohaterowie sami przekopują się po 8 minutach na każdej mapie | bez tego zamknięta brama dawałaby grę, której nie da się przegrać | `SecondsToOpenGate` w `MapPlan.cs`
2026-12-26 | Sześć utrudnień do wyboru, tylko w pojedynczych lochach | krainy kampanii mają własne reguły i własny balans | `Burdens.cs`
2026-12-26 | Premie do sławy (20 do 60%) wynikają z pomiaru, o ile wcześniej pada z danym utrudnieniem dobry robot | nagroda ma odpowiadać trudności, a nie przeczuciu | `WorthOf` w `Burdens.cs`
2026-12-26 | Mapa dnia powstaje z daty UTC, zawsze jest bez końca, z dwoma utrudnieniami i na średnim poziomie | wszyscy grają tę samą bez serwera, a jedna zasada pozwala porównywać wyniki | `Daily` w `MapPlan.cs`
2026-12-26 | Mapę dnia można powtarzać, liczy się najlepsza próba | zakaz i tak dałoby się obejść, a wyniki zostają tylko w przeglądarce gracza | `Settle` w `Records.cs`
2026-12-26 | Nie ma wspólnej tabeli wyników | wymagałaby serwera i danych graczy, czego plan nie przewiduje | osobne zadanie
2026-12-26 | Rekordy i osiągnięcia zapisują się dopiero na końcu rozgrywki, osobno od zapisów gry | jedno miejsce rozliczenia i brak nabijania wyniku wczytywaniem | `Conclude` w `GameBootstrap.cs`
2026-12-26 | Nagrodą za utrudnienia jest sława i osiągnięcia, a nie premie do następnych gier | stałe premie psułyby porównywanie wyników i mapę dnia | `Records.cs`
2026-12-26 | Kronika zapisuje fakty, a nie gotowe zdania, i pokazuje 9 najciekawszych na ekranie końcowym | dzięki temu działa w obu językach i nie jest listą poległych | `Annals.cs`
2026-12-26 | Muzyka to trzy pętle syntezowane przy starcie, z osobnym wyłącznikiem w menu pauzy | bez plików dźwiękowych i licencji, tak jak reszta dźwięków | `Soundscape.cs`
2026-12-28 | Napisy jednowierszowe w menu zmniejszają się, gdy nie mieszczą się na stronie | długi tekst nie zawinie się już na sąsiedni wiersz | `Line` w `GameMenu.cs`
2026-12-28 | Podpowiedzi narzędzi, rady i opisy bohaterów po polsku to pełniejsze zdania, a angielskie zostają bez zmian | urywane zdania brzmiały jak kalka z angielskiego | teksty w `GameHud.cs`
2026-12-28 | Chochlik z graczem w środku kopie każdą skałę przed sobą, także nieoznaczoną, ale nie walczy | chochliki nie biorą udziału w walkach, więc bohaterowie też ich nie biją | `StrikeAhead` w `ImpAI.cs`
2026-12-28 | Dłoń przy krawędzi okienka zamienia się w zwykłą strzałkę | interfejs rysuje się nad lochem i zasłaniał dłoń | `IsCovered` w `HandView.cs`
2026-12-28 | Cel misji ma stały panel w prawym górnym rogu, a licznik celu przeniósł się tam znad mapy; okienka zdarzeń otwierają się pod nim | cel ma być widoczny zawsze, bez wchodzenia w pauzę | `BuildGoal` w `GameHud.cs`
2026-12-28 | Łapa pochyla się w ruchu, dociska palec przy kliknięciu i bębni palcami w bezruchu | lekka animacja na życzenie, bez wpływu na celowanie | `_lean`, `_press` i `drum` w `HandView.cs`
2026-12-28 | Utrata blokady myszy w przeglądarce kończy wcielenie | przeglądarka przechwytuje Esc, więc gra nie dostaje klawisza | `stickyCursorLock` w `PossessionView.cs`
2026-12-28 | Wiadomości o wydarzeniach zostają u góry 60 s (najwyżej 6), klik przenosi kamerę i zdejmuje wiadomość; potwierdzenia bez miejsca znikają po 7 s | tak działa lista nieprzeczytanych, a menu i wcielenie wstrzymują odliczanie | `Life`, `MostToasts` i `Say` w `GameHud.cs`
2026-12-28 | Wiadomość nie prowadzi w nieodkryte miejsce, a o ruchach rywala prowadzi do własnego serca | klik nie może zdradzać tego, co kryje mgła | `PlaceOf` w `GameHud.cs`
2026-12-28 | Chochliki bronią serca dopiero, gdy bohater w nie bije, a w pobliżu nie ma stwora albo została połowa zdrowia; same nie giną, więc biją słabo (2 na sekundę) | ostateczna obrona na prośbę, bez robienia z chochlików darmowej załogi | `Besieger` w `DungeonHeart.cs`, `Blow` w `ImpAI.cs`
2026-12-28 | Wersja w menu to data i skrót commita, nadawane przy buildzie | nie trzeba pamiętać o podbijaniu numeru, a od razu widać, z czego jest strona | `Version` w `BuildWebGL.cs`
2026-12-28 | Zawalenie stropu ma własne zdarzenie `Incidents.Fell` z polami, które się zasypały | `TileChanged` odpala się też przy kopaniu i budowie, a huk i wstrząs mają być raz na zawalenie | usunąć `OnRoofFell` w `Stagehand.cs`
2026-12-28 | Pięć ręcznych slotów zapisu, dawny jest pierwszym z nich; zajęty zastępuje się drugim kliknięciem | prośba o wiele zapisów bez ryzyka nadpisania przez pomyłkę | `ByHand` w `SaveGame.cs`, `SavePages.cs`
2026-12-28 | Zapisy są kompresowane (gzip), stare bez kompresji nadal się wczytują | przeglądarka daje 1 MB na wszystkie zapisy razem, a duża mapa bez kompresji to ćwierć tego | `Pack` w `SaveGame.cs`
2026-12-29 | Cukrowa Kraina to czwarty, najłatwiejszy poziom i zawsze ma cukierkowy wygląd; na innych poziomach wygląd włącza osobny przycisk w menu | dziecko klika jedną kartę i ma wszystko, a domyślna gra się nie zmienia | `Difficulty.Gentle` w `MapPlan.cs`, `Dress` i `Lang.Sweet` w `GameBootstrap.cs`
2026-12-29 | Na łatwym poziomie pokonany słodziak idzie spać i wraca zdrowy, a ciasto odrasta w minutę | nikt nie ginie i nie da się przegrać, a goście nadal mają po co przychodzić | `Sheltered` w `CreatureAI.cs`, `Unbreakable` w `DungeonHeart.cs`
2026-12-29 | Łatwy poziom daje ćwierć sławy i nie zalicza dokonań „bez strat” | inaczej rekordy zdobywałoby się bez ryzyka | `FameFactor` i warunki dokonań w `Records.cs`
2026-12-29 | Cukierkowe teksty leżą w jednym pliku i podmieniają zwykłe po angielskiej wersji; reszta ma podmieniane pojedyncze słowa | zwykłe teksty zostają nietknięte, a żartów nie trzeba dopisywać w dwudziestu plikach | usunąć `SweetTalk.cs` i warunek w `Lang.T`
2026-12-29 | Kampania, rywal i utrudnienia zostają dostępne także na łatwym poziomie | prośba dotyczyła zasad i wyglądu, a chować gotowe tryby można później | `ShowTitle` w `GameMenu.cs`
2026-12-29 | Zasada „bez końca” nie działa na łatwym poziomie | tam nikt nie może przegrać, więc rozgrywka nigdy by się nie skończyła i nie trafiła do księgi | warunek `plan.Gentle` w `MapCatalog.Make` (`MapPlan.cs`)
2026-12-30 | Mankiet cukrowej ręki to osobna siatka z ziarenkami cukru, a nie glina ze `Sculpt` | tak drobny cukier wymagałby zbyt gęstej siatki i długiego liczenia przy starcie | usunąć `ModelsSweetCuff.cs` i linię w `HandView.Configure`, koraliki przywrócić z `1177399`
2026-12-30 | Czytanie na głos działa zawsze w cukierkowym wyglądzie, bez osobnego przełącznika, z głośnością z menu pauzy (0 wycisza) | dziecko nie musi niczego włączać | usunąć linię z `ReadAloud` w `GameBootstrap.CreateView`
2026-12-30 | Głos czyta zawsze z pełną głośnością, a muzyka i dźwięki cichną wtedy do 20%; suwak w menu ścisza tylko grę, 0 wyłącza też czytanie | muzyka zagłuszała głos, a głosu nie da się wzmocnić ponad 100% | `Hushed` w `ReadAloud.cs`
2026-12-30 | W Edge czyta Zofia (naturalny głos przez internet), a w innych przeglądarkach i bez sieci głos systemowy | Zofia brzmi dużo naturalniej, ale udostępnia ją tylko Edge | usunąć warunek z `Zofia` w `Speech.jslib`
2026-12-31 | Straże na górze są silniejsze niż w pierwszym szkicu i z każdym najazdem rosną o 12% | przy słabszych robot wysyłający wszystkich bez przerwy nie ponosił żadnych strat | liczby `Guard` i `GuardGrowth` w `OutingCatalog.cs`
2026-12-31 | Kryterium etapu złagodzone: bezmyślne wypady kosztują kilka razy więcej stworów, a serce dopiero na poziomie Bezlitosnym | na Nikczemnym portal na bieżąco uzupełnia załogę, więc sama strata stworów nie wystarcza do porażki | `OutingBalanceChecks` w `OutingChecks.cs`
2026-12-31 | Okno wypraw zatrzymuje czas gry | wybór załogi wymaga czytania, a tempo bez pośpiechu sprawdziło się w próbie | `GameClock.Stopped` w `OutingPages.cs`
2026-12-31 | Ozdoby leżą na półce nad mapą, a nie na pasku narzędzi; jedno kliknięcie stawia jedną, skrót O | pasek zajmuje już całą dostępną szerokość | `BuildShelf` w `OutingPages.cs`
2026-12-31 | Wypraw nie ma na Dwóch Tronach, mapie dnia ani w kampanii | tak zakłada plan etapu 1 | `MapPlan.Outings`
2026-12-31 | Testy wypraw biegną w osobnym procesie obok reszty | cały zestaw trwa dzięki temu 36 s | lista `$beside` w `run.ps1`
2026-12-31 | Miejsce popada w ruinę tylko po pełnym zwycięstwie i nigdy w Cukrowej Krainie | połowa łupu ma być wyjściem bez skutków, a wycieczki dziecka nie mogą nikomu szkodzić | warunek `won && !_plan.Gentle` w `Outings.ComeHome`
2026-12-31 | Skutki obejmują także najazd już zapowiedziany | inaczej gracz czekałby dwa najazdy, żeby zobaczyć, co dała wyprawa | `HeroManager.Plunder`
2026-12-31 | Urazę zostawia tylko Zagroda, a nie każde miejsce jak w etapie 1 | pozostałe miejsca mają teraz własne odpowiedzi | `HeroChronicle.Wrong` w `Outings.ComeHome`
2026-12-31 | Połowa stworów, które by zginęły na wyprawie, trafia do niewoli, a naraz siedzi tam tylko jeden | jeden cel ratunkowy da się pokazać i zapamiętać | `Imprison` w `Outings.cs`
2026-12-31 | Wypraw nie ma też w Pierwszym Wykopie | ta kraina uczy podstaw i nie pozwala budować komnat | koniec `Lands.Plan`
2026-12-31 | `WavePlanner` zostaje bez zmian, okolica zmienia gotowy plan | skutki trzeba nakładać również na najazd ułożony wcześniej | `Surroundings.Bend`
2026-12-31 | Wyprawy są w kampanii poza Pierwszym Wykopem, Oblężoną Salą i Milczącym Portalem; zastępuje wcześniejszy wpis o braku wypraw w kampanii | tak zakłada plan etapu 2 | `plan.Outings` na końcu `Lands.Plan`
2026-12-31 | Jeniec czeka trzy najazdy, a nawróconego bohatera ludzie nie biorą do niewoli drugi raz | tyle samo, ile trwa odbudowa, więc gracz pamięta jedną liczbę | `RaidsToTurn` w `Outings.cs`
2026-12-31 | Odbudowana strażnica przyspiesza najazdy o 15% już do końca gry | opis w planie mówi, że po odbudowie widzi więcej, i nie podaje końca | `EarlyPace` w `Surroundings.cs`
2026-12-31 | „Zacznij etap 3” uznane za zgodę na przebudowę `HeroAI` | plan opisywał ją jako część tego etapu | commit b22f024
2026-12-31 | Wypady z zamku to zwykłe najazdy na serce, wychodzące bramą na dziedzińcu | załoga nie opuszcza posterunków, więc wypad jej nie osłabia i nie trzeba drugiego zegara | `case MapKind.Fortress` w `MapPlan.cs`
2026-12-31 | Puste posterunki obsadzają nowi co 80 s, ale nie wtedy, gdy w murach są stwory gracza | bez tego zamek dałoby się wybić po jednym obrońcy | `SecondsToRelieve` w `Fortress.cs`
2026-12-31 | W zamku nie da się budować ani upuszczać stworów | inaczej można by je przenieść ręką prosto pod dzwon | `Vetoes`, `Veto` i `Barred` w `Fortress.cs`
2026-12-31 | Księga zbiegów zapisuje uciekinierów z każdej gry, także z kampanii, najwyżej 12, a w zamku staje czterech | załoga złożona z samych weteranów byłaby za silna | `Remembered` i `InCastle` w `Fugitives.cs`
2026-12-31 | Twierdza nie ma wypraw, zdarzeń ani gry bez końca | brama bohaterów stoi w zamku, a mapa musi się skończyć | `MapCatalog.CanBeEndless` i `case MapKind.Fortress`
2026-12-31 | Siła obrońców ×1,6 | przy 1,8 i 2,2 roboty przegrywały mostem lub podkopem co najmniej połowę prób | `GuardStrength` w `MapPlan.cs`
2026-12-31 | Wyczyn za wszystkie mapy nazywa się „Komplet lochów” i wymaga teraz także Twierdzy; kto miał go wcześniej, zachowuje go | map jest sześć, więc „pięć” byłoby nieprawdą | `Records.cs`, `SweetTalk.cs`
2026-12-31 | „Narada wojenna” wysyła na Twierdzy trzech dowódców wśród wypadów z zamku | utrudnienie dawało sławę i nic nie robiło; roboty dalej wygrywają bramą i mostem | warunek przy `Council` w `PlanWar`, `HeroManager.cs`
2026-12-31 | Raport z partii jest zawsze pisany zwykłymi słowami, także w cukierkowym wyglądzie | dzięki temu raporty różnych osób da się porównać | usunąć `Plainly` w `PlayLog.cs`
2026-12-31 | Przestój to 30 s bez kliknięcia, klawisza i kółka; sam ruch myszy się nie liczy | poruszona przypadkiem mysz ukrywałaby przestoje | `LullSeconds` w `PlayLog.cs`, `acted` w `PlayLogger.cs`
2026-12-31 | Raport zapisuje najwyżej 600 zdarzeń | wystarcza na zwykłą partię, a zapis gry nie puchnie w grze bez końca | `MostNotes` w `PlayLog.cs`
2026-12-31 | Raporty wychodzą same, ale dopiero po zgodzie wyrażonej przy pierwszym uruchomieniu | autor zmienił wcześniejsze „nic nie wysyła się samo”; partie przerwane w połowie mówią najwięcej | `HasToAsk` w `Mailbox.cs`
2026-12-31 | Z Cukrowej Krainy nic nie jest wysyłane, także gdy wybrano tylko jej wygląd | grają w niej dzieci | warunek przy `Logger.Configure` w `GameBootstrap.cs`
2026-12-31 | n8n przyjmuje najwyżej 300 raportów dziennie i nie zapisuje przebiegów | adres jest widoczny w publicznej grze, a w przebiegu byłby adres IP | `Sprawdź raport` i `settings` w `Tools/n8n/grimburrow-raport.json`
