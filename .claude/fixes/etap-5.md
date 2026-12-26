# Etap 5, runda 1 poprawek po recenzji

Poprawione:
- W trybie bez końca najazd nie zapowiada już więcej bohaterów, niż mieści się w lochu (10); wcześniej od ok. 20. najazdu nadmiar przepadał, w tym weterani z kroniki.
- Kronika nie uśmierca bohatera, który trafił do więzienia.
- Zdanie o sercu, które „biło dalej”, pojawia się dopiero, gdy serce przetrwało najazd.
- Mapa dnia skończona po nowszej ma własny komunikat i nie udaje pierwszego wyniku.
- Zerowa sława nie pokazuje „rekord wynosi nadal 0”.
- Rekord najazdów w interfejsie to najdłuższa gra, a nie ta z największą sławą.
- Pokonywanie w kółko tego samego więźnia nie daje już sławy.
- Nuty basu wygasają przed końcem zamiast się urywać.
- Pliki `PerformanceTestRun*` z buildu są w `.gitignore`; komentarz przy `Storm()` wrócił na miejsce.

Znalezione w przeglądarce i poprawione:
- Wybrana karta prawie nie różniła się od pozostałych (jaskrawość obrazka kończy się na 100%), także przy starszym wyborze mapy. Dostała podświetlenie.
- Opis „Bez pochodni” nie mieścił się w ramce.
- Kronika na ekranie końcowym bywała listą poległych; powtórki ważą teraz coraz mniej.

Znalezione przez roboty i poprawione:
- „Jałowa skała” kończyła grę po kwadransie, więc złota ubywa w niej mniej.
- Premie do sławy odpowiadają teraz zmierzonej trudności.

Nieruszone: strażnicy grobowca obniżają na chwilę licznik najazdów o 1; „Bez ksiąg” na Wyrobisku Skąpca daje pełną
premię, choć część komnat i tak jest tam zakazana; dwie karty przeglądarki naraz nadpisują sobie księgę.

Sprawdzone: pełne testy z nowymi przypadkami, roboty bez końca i z każdym utrudnieniem, przegrana bez końca i wygrana
na Dwóch Tronach w buildzie, zapis z etapu 4.

Niesprawdzone: brzmienie muzyki (nie było odsłuchu), gra z żywymi graczami.
