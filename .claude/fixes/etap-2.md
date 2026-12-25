# Etap 2, runda 1 poprawek po recenzji

Poprawione (wszystkie 11 uwag):
- Wyrobisko Skąpca: bohaterowie sami przekopują się po 6 minutach (`DigInAfter`), więc nie da się wygrać za zamkniętą bramą.
- Przekupiony bohater znika z panelu najazdu; szukanie badań pomija to, czego mapa zabrania.
- Zapis: sprawdzane są też numery pokoi, pól, badań i cele chochlików; gdy mimo to się nie wczyta, gra wraca na tytuł.
- Usunięcie autozapisu po końcu gry jest od razu utrwalane.
- Odcięty bohater nie oddaje ciosu za każdy otrzymany; zawał nie zamyka nikogo w jednym polu.
- Znaleziony pokój sprzedaje się za zero; złoto z drogi przekopanej przez bohaterów zostaje na ziemi.
- Samouczek po wczytaniu nie każe kopać od nowa.

Znalezione przy okazji: grobowiec otwarty przed pierwszym najazdem kończył grę w 4-6 minucie, teraz jest wtedy zwykłym skarbem.

Sprawdzone: testy bez Unity, roboty na Wyrobisku, Otchłani i Komnatach, zapisy z partii robotów wczytane w buildzie WebGL.
Niesprawdzone: liczba klatek w widocznym oknie na zwykłym laptopie.
