# Próba z graczami

Plan z 31.12.2026. Etap 1 jest wydany, etap 2 trwa, a etap 3 czeka na zgodę i na raporty. Następuje po `WYPRAWY.md`, którego trzy etapy są już wydane.

## Po co

Zwykłe poziomy zna dziś tylko autor i roboty. Roboty sprawdzają, czy da się wygrać, ale nie powiedzą, w którym miejscu
ktoś się znudził, zgubił albo przestał rozumieć, co się dzieje. Zanim powstanie cokolwiek nowego, trzeba zobaczyć,
jak gra wygląda w rękach kogoś, kto widzi ją pierwszy raz. W tym planie nie ma nowych komnat, stworów ani map.

## Na jakie pytania ma odpowiedzieć

1. Czy nowy gracz bez pomocy dochodzi do pierwszego najazdu z działającym lochem?
2. Kiedy podejmuje pierwszą prawdziwą decyzję i gdzie potem czeka z założonymi rękami?
3. Co go pokonuje i czy rozumie dlaczego?
4. Czy po skończonej partii chce zagrać jeszcze raz?
5. Czy gra chodzi płynnie na zwykłym komputerze?

## Etap 1. Raport z partii

Gra zapisuje przebieg partii i na koniec pokazuje go jako zwykły tekst z przyciskiem „Kopiuj raport”. Gracz sam wkleja go
do wiadomości, a w raporcie nie ma imienia, adresu ani niczego spoza gry.

**Wysyłka za zgodą (dodana po wydaniu etapu 1).** Przy pierwszym uruchomieniu gra pyta, czy może wysyłać raporty autorowi.
Bez zgody nic nie wychodzi z komputera gracza, a zdanie można zmienić na stronie raportu. Raport wychodzi po końcu partii
oraz przy schowaniu lub zamknięciu karty, więc docierają też partie przerwane w połowie. Z Cukrowej Krainy nic nie jest
wysyłane, bo grają w niej dzieci. Raporty odbiera n8n (`Tools/n8n/grimburrow-raport.json`).

**Co jest w raporcie**

| Część | Zawartość |
| --- | --- |
| Nagłówek | wersja gry, mapa, poziom trudności, ziarno mapy, język, wynik, czas gry i czas prawdziwy |
| Oś czasu | pierwsze użycie każdego narzędzia, pierwsza komnata każdego rodzaju, otwarty portal i brama, najazdy, wypłaty, śmierć stworów, rany serca |
| Samouczek | ile trwał każdy krok, a jeśli gracz go wyłączył, to na którym |
| Przestoje | chwile, w których przez co najmniej 30 s gracz niczego nie zrobił, choć gra nie była zatrzymana, i co się wtedy działo |
| Złoto | stan skarbca co minutę i każda nieopłacona wypłata |
| Koniec | kto zniszczył serce, ilu było wtedy obrońców i ilu bohaterów |
| Płynność | typowy czas klatki, najgorsze 5% klatek i rozmiar okna |

**Gdzie go znaleźć**

- Na ekranie końcowym i w menu pauzy, bo najwięcej powie raport kogoś, kto przerwał w połowie.
- Na ekranie tytułowym jako „Raport z ostatniej partii”, na wypadek zamknięcia karty.

**Jak to zbudować**

- Nowa klasa `PlayLog` tylko słucha, tak samo jak `Annals`. Partia bez niej przebiega identycznie i pilnuje tego test.
- Dane leżą w `GameState`, więc raport przetrwa zapis i wczytanie gry. W starszych zapisach będzie po prostu pusty.
- Kopia ostatniego raportu ma własny klucz w PlayerPrefs i odświeża się co minutę.
- Kopiowanie w przeglądarce wymaga małej wtyczki obok `Speech.jslib`. Zakładam, że schowek zadziała po kliknięciu w Chrome i Edge,
  ale tego jeszcze nie sprawdziłem. Gdyby przeglądarka odmówiła, tekst pokaże się w okienku do ręcznego zaznaczenia.
- Roboty z testów też dostaną raport, więc wyniki graczy będzie z czym porównać.

**Koniec etapu:** raport z rozegranej partii daje się skopiować z wersji na stronie, a testy przechodzą. Przy okazji mierzę
płynność w widocznym oknie przeglądarki, bo ten punkt `PLAN.md` jest otwarty od początku.

## Etap 2. Próba

**Kto:** od trzech do pięciu osób, które nie widziały gry. Dobrze, gdy przynajmniej jedna zna strategie, a jedna prawie nie gra.

**Co dostają:** link i jedno zdanie: „Zagraj na Jaskini na poziomie Leniwy, najwyżej 45 minut, i przyślij raport”.
Bez tłumaczenia zasad, bo właśnie to sprawdzamy. Kto ma ochotę, gra potem drugi raz na dowolnej mapie.

**Pytania po grze:**

1. W którym momencie nie było wiadomo, co robić?
2. Co się dłużyło, a co działo się za szybko?
3. Dlaczego partia skończyła się tak, a nie inaczej?
4. Co było najfajniejsze?
5. Czy zagrasz jeszcze raz? Jeśli nie, to co by Cię przekonało?

**Jeśli da się usiąść obok:** patrzeć i nie podpowiadać. Notować, gdzie gracz szuka czegoś wzrokiem i o co pyta.

**Mój udział:** przygotuję treść wiadomości i zestawię raporty w jednej tabeli. Zaproszenia wysyła autor gry.
Do repozytorium trafiają tylko wnioski, bez imion i bez wklejonych rozmów.

## Etap 3. Poprawki

Każda zmiana ma wynikać z czegoś, co widać w raportach. Problem, który miała jedna osoba, zapisuję. Ten, który
powtórzył się u dwóch, poprawiam.

| Co widać w raportach | Co zmieniam |
| --- | --- |
| gracz utknął na kroku samouczka | treść kroku, podświetlenie miejsca albo podział na dwa kroki |
| długi przestój przed pierwszym najazdem | wcześniejsza pierwsza decyzja albo krótszy czas do najazdu |
| przegrana w pierwszych trzech najazdach | słabsze pierwsze fale albo wyraźniejsze ostrzeżenie |
| nieopłacone wypłaty, których nikt się nie spodziewał | wcześniejsza zapowiedź wypłaty |
| narzędzie, którego nikt nie użył | lepsza podpowiedź, a dopiero potem pytanie, czy jest potrzebne |
| gracz nie wie, dlaczego przegrał | jedno zdanie o przyczynie na ekranie końcowym |
| zbyt wolna gra | uproszczony obraz dla słabszych komputerów |

Po każdej zmianie liczb przechodzą wszystkie testy z robotami, bo łatwiej dla nowych nie może znaczyć nudno dla reszty.

## Po czym poznamy, że się udało

To założenia projektowe i mogą się zmienić po pierwszych raportach.

- Cztery osoby na pięć budują skarbiec, legowisko i wylęgarnię przed pierwszym najazdem.
- Pierwsza decyzja, czyli wybór badań, wypad albo komnata spoza samouczka, zapada w ciągu 8 minut.
- Przed pierwszym najazdem nikt nie ma przestoju dłuższego niż 90 sekund.
- Każdy, kto przegrał, umie powiedzieć dlaczego.
- Co najmniej połowa mówi, że zagra jeszcze raz.

## Czego nie robić

- Wysyłania czegokolwiek bez wyraźnej zgody gracza ani czegokolwiek poza raportem.
- Zmian w zasadach Cukrowej Krainy, bo jej spokojne tempo już się sprawdziło.
- Nowej zawartości. Pomysły graczy zapisuję na później.

## Ryzyka

- **Mało osób.** Pięć raportów pokaże najgorsze miejsca, ale nie rozstrzygnie drobnych różnic w balansie.
- **Uprzejmość.** Znajomi chwalą, dlatego ważniejsze od ocen jest to, co zrobili w grze.
- **Raport nie zna powodów.** Pokaże przestój, ale nie powie, czy gracz się nudził, czy podziwiał widok. Od tego są pytania.
