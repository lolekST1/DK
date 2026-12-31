# Próba z graczami, etap 1, runda 1

Poprawiono po recenzji:
- Raport zachowany po przegranej nie wiedział, kto rozbił serce, bo zapisywał się o krok za wcześnie.
- Ukończony samouczek wyglądał jak utknięcie na ostatnim kroku.
- Nazwy kroków samouczka były w raporcie cukierkowe, a po zmianie języka zapisywały się drugi raz. Teraz są numerami.
- Pierwsza wykopana skała mogła należeć do rywala. Liczy się pierwsza skała zaznaczona przez gracza.
- Brakowało sprzedaży, ozdób i mostu wśród narzędzi, a także języka i wyglądu w nagłówku.
- Na mapie z rywalem raport nie podawał liczby jego stworów.
- W cukierkowym wyglądzie kliknięcie raportu czytało go na głos.
- „Bez końca” pojawiało się dwa razy.

Zostawiono:
- Przesuwanie kamery samą krawędzią ekranu liczy się jako przestój.
- Kto wyjdzie z ekranu raportu przy otwartym pytaniu przeglądarki o schowek, a potem odmówi, może nie móc użyć Ctrl+C. Zostaje menu pod prawym przyciskiem.

Poprawiono po obejrzeniu gry:
- Po odmowie schowka przycisk dalej pokazywał „Skopiowano” z poprzedniej próby.

Sprawdzono: cały zestaw testów z robotami, build WebGL, a w przeglądarce raport z menu pauzy, z ekranu końca i z ekranu tytułowego,
przewijanie, kopiowanie i okno do ręcznego kopiowania. Typowa klatka trwała 16–17 ms w oknie 1440x1080.
Nie sprawdzono: zapisu do prawdziwego schowka systemu (w teście był podstawiony), Firefoksa i Safari oraz raportu w cukierkowym wyglądzie na ekranie.
