# Etap 3, runda 1 poprawek po recenzji

Poprawione:
- Wędrowiec nie prosi o pracę, gdy loch jest pełny (Arena Popiołów ma limit 5 stworów).
- Bohaterowie zapowiedziani już do następnego najazdu przechodzą do kolejnej krainy.
- Zapis wygranej krainy albo innej kampanii nie jest już proponowany; kampania ma własny autozapis.
- Pasek stanu mówi o szturmie na serce, a wskazówka o przenosinach nie zasłania najazdu ani wypłaty.
- Mistrz Oblężeń po walce zaczyna kopać od nowa, a nie kończy skały z daleka.
- Dowódcy nie da się przekupić; stare księgi nie uczą tego, czego kraina zabrania.
- Zatopione Schody mają bibliotekę w ruinach; poprawione opisy Jałowej Żyły i drogi do Wzgórza.
- Usunięte wydruki robotów (`robots/`), które trafiły do repo przez pomyłkę.

Znalezione przy okazji: Mistrz Oblężeń nigdy nie kopał w prawdziwej grze, bo podłoga była tańsza od skały. Nazwy na mapie świata wchodziły na siebie.

Nieruszone: `TryFindLit` bierze ostatniego oświetlonego, nie najbliższego; po przenosinach serca zostaje blask w starym miejscu.

Sprawdzone: testy bez Unity, obie drogi kampanii, roboty w pięciu krainach, sceny dowódców, wędrującego serca, mapy świata i ekranów końca w buildzie WebGL.
Niesprawdzone: liczba klatek w widocznym oknie na zwykłym laptopie, zapis sprzed etapu 3 wczytany w buildzie, próba z żywymi graczami.
