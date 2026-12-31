# Plan rozwoju gry

Stan na 26.12.2026. Wszystkie pięć etapów jest zbudowanych razem z przebudowami, a próba z dorosłymi graczami nadal przed nami. Etap 5 wydany 26.12.2026.
W Cukrową Krainę zagrało już jedno dziecko i gra się spodobała. Dalszy rozwój opisuje `WYPRAWY.md`.

## Cel

Gra, do której wraca się przez wiele wieczorów. Pojedyncza mapa trwa 30–45 minut, kampania ma 12 map
(6–9 godzin), a po niej zostaje tryb bez końca. Te liczby są założeniem projektowym i sprawdzimy je na graczach.

## Dlaczego dziś gra szybko się kończy

| Co jest teraz | Skutek |
| --- | --- |
| 45 s do pierwszego najazdu, potem 5 fal co 90 s i Lord | od otwarcia bramy do finału mija ok. 8 minut |
| Mapa 32×32, ok. 10% pól ze złotem po 50 sztuk | w skale leży ok. 5000 złota, a pełna załoga bierze ok. 200 na minutę, więc dłuższa gra musi się załamać |
| 3 budowle gracza i 3 gatunki stworów, które same idą się bić | na każde zagrożenie jest jedna odpowiedź: więcej stworów |
| Rycerz i złodziej na zmianę, zawsze pojedynczo | po trzeciej fali nic już nie zaskakuje |
| Po wygranej jest tylko „nowa mapa” | wynik niczego nie zmienia i nie ma do czego wracać |

## Pomysł, który ma odróżnić tę grę

**Świat na górze pamięta.** Każdy bohater ma imię. Kto ucieknie, wraca silniejszy i z urazą: okradziony skarbiec
sprowadza kolejnych złodziei, a rycerz pobity przez trolla przychodzi z bronią na trolle. Stwory też mają imiona,
cechy i wspomnienia. Dzięki temu gracz opowiada potem własną historię, a nie przebieg poziomu. Podstawa już
istnieje, bo gra liczy bohaterów, którzy uciekli.

Trzy zasady dla każdej nowej rzeczy:

1. Daje graczowi wybór, a nie tylko większą liczbę.
2. Ma słaby punkt, więc żadna strategia nie działa zawsze.
3. Jest widoczna w lochu, a nie tylko w tabelce.

## Etapy

### Etap 1. Jedna mapa, która naprawdę wciąga

Dopóki jedna mapa nie bawi, kampania tylko powieli nudę. Dlatego to jest pierwsze.

- **Ekonomia bez końca:** żyła klejnotów, której nie da się wyczerpać, ale leży daleko i trzeba jej bronić.
- **Jedzenie:** wylęgarnia i głód. Druga potrzeba obok snu, która wymusza planowanie układu lochu.
- **Biblioteka:** stwory badają zaklęcia i budowle, a gracz wybiera kolejność. Dziś wszystko jest dostępne od razu.
- **Warsztat, drzwi i pułapki:** obrona miejscem, a nie tylko załogą.
- **Osiem gatunków zamiast trzech:** każdy przychodzi do innej budowli i ma ulubioną pracę, a niektóre się nie znoszą.
- **Drużyny bohaterów:** łucznik, kapłan, czarodziej i saper chodzą razem i wymagają różnych odpowiedzi.
- **Bohaterowie z pamięcią:** imiona, powroty i urazy opisane wyżej.
- **Prędkość gry** ×1, ×2, ×3 i krótkie wprowadzenie w trakcie pierwszej mapy.

*Gotowe, gdy:* trzy osoby, które gry nie znały, dochodzą do finału, a co najmniej dwie same zaczynają drugą mapę.
Jeśli nie, poprawiamy ten etap i nie idziemy dalej.

### Etap 2. Zapis i większe mapy

- Zapis i wczytanie w dowolnej chwili oraz automatyczny zapis co kilka minut.
- Mapy do 64×64 z terenem: woda, lawa, twarda skała i opuszczone komnaty do odkrycia.
- Mapa jako osobny opis (cele, fale, dostępne budowle), a nie stałe wpisane w start gry.
- Zdarzenia losowe z decyzją, na przykład kupiec, zdrajca albo zawał korytarza.

*Gotowe, gdy:* zapis w środku najazdu wczytuje się z identycznym stanem, a mapa 64×64 trzyma płynność na zwykłym laptopie.

### Etap 3. Kampania

- 12 krain na mapie świata z rozgałęzieniami, więc jedno przejście nie pokazuje wszystkiego.
- Każda kraina wprowadza jedną nową rzecz i jedną zmianę zasad: loch bez złota, oblężenie od startu, ucieczka
  z sercem na nowe miejsce, ciemność bez pochodni.
- Po każdej krainie gracz zabiera jednego wybranego stwora i jedno trwałe ulepszenie.
- Czterech dużych przeciwników z własnym sposobem walki. Powracają ci bohaterowie, którzy wcześniej uciekli.

*Gotowe, gdy:* kampanię da się przejść od początku do końca, a żadne dwie krainy nie wygrywają się tak samo.

### Etap 4. Mroczna strona

- Więzienie i przeciąganie pokonanych bohaterów na swoją stronę.
- Wejście w skórę stwora i chodzenie po własnym lochu z jego oczu.
- Rywal: drugi władca, który kopie, buduje i atakuje na tej samej mapie. To najdroższy element planu.

*Gotowe, gdy:* rywal wygrywa z graczem, który nic nie robi, i przegrywa z tym, który gra rozsądnie, bez oszukiwania na złocie.

### Etap 5. Powód, żeby wracać

- Tryb bez końca z rosnącym naciskiem i własnym rekordem.
- Mapa dnia: wszyscy grają tę samą.
- Warunki do wyboru przed grą (utrudnienia za większą nagrodę), osiągnięcia i kronika lochu z najciekawszymi zdarzeniami.
- Muzyka reagująca na sytuację, wersja polska i wydanie.

## Co trzeba przebudować

Te zmiany są potrzebne, żeby nowe rzeczy dało się wbudować naturalnie. Każdą zaczynam dopiero po zgodzie.

| Przebudowa | Po co | Kiedy |
| --- | --- | --- |
| Praca stwora jako osobny element zamiast rozbudowy `CreatureAI` | jedzenie, badania, warsztat i ulubione zajęcia | początek etapu 1 |
| Skład fal poza `HeroManager` | drużyny, powroty, później scenariusze | etap 1 |
| Stan gry możliwy do zapisania | dziś jest rozrzucony po obiektach sceny | początek etapu 2 |
| Opis mapy poza `GameBootstrap` | kampania | etap 2 |

## Jak pilnować, żeby się nie nudziło

- **Automatyczne rozgrywki.** Testy działają bez Unity, więc można dodać prostego gracza-robota i rozegrać setki map.
  Jeśli jedna strategia wygrywa zawsze, balans jest zły.
- **Nowa decyzja co kilka minut.** Na każdej mapie zapisujemy, kiedy gracz pierwszy raz musiał wybrać. Dłuższa przerwa to błąd do poprawienia.
- **Żywi gracze po każdym etapie.** Robot sprawdzi balans, ale nie powie, czy gra jest przyjemna.

## Ryzyka

- **Nazwa.** „Dungeon Keeper” to marka Electronic Arts. Przed publicznym wydaniem gra potrzebuje własnego tytułu,
  a stwory i budowle własnych nazw. Najlepiej zmienić to w etapie 1.
- **Rozrost.** Każdy etap kończy się grywalną wersją, więc można skończyć po dowolnym z nich.
- **Płynność.** Nie jest jeszcze zmierzona w widocznym oknie przeglądarki. Trzeba to zrobić przed powiększeniem map.

## Czego nie robić

Gry sieciowej, pięter i edytora map. Kosztują dużo, a nie odpowiadają na pytanie, czy chce się zagrać jeszcze raz.

## Inne drogi

- **Krótkie podejścia zamiast kampanii:** etap 1, potem od razu etap 5 z losowymi ulepszeniami między mapami. Taniej
  o etap 3 i dobrze pasuje do losowych map, ale słabiej opowiada historię.
- **Najpierw rywal:** etap 4 przed kampanią. Najbliżej klasycznych strategii i najbardziej ryzykownie, bo dobry
  komputerowy przeciwnik jest trudny.

Zalecana jest kolejność z tego dokumentu. O wyborze między kampanią a krótkimi podejściami można zdecydować po etapie 1,
bo do tego miejsca praca jest wspólna.
