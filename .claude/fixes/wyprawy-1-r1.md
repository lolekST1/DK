# Wyprawy, etap 1, runda 1

Poprawiono po recenzji:
- Raport ze Strażnicy obiecywał wieści o dwóch najazdach także wtedy, gdy drużyna zdobyła je tylko o jednym.
- Skrót O wybierał sztandar, choć na półce leżało coś innego. Teraz bierze to, co jest, a przy pustej półce nic nie robi.
- Przy ponad 12 stworach (nawróceni jeńcy są ponad limit portalu) kafelki w oknie wchodziły na prognozę i przycisk „Wyślij”. Teraz się zmniejszają.
- Zapis zrobiony w chwili, gdy ktoś zginął na wyprawie, nie dawał się wczytać. `SaveGame.IsSound` przepuszcza poległych, bo i tak zaraz znikają z listy.
- Pod otwartym oknem ruszała się kamera, a zamknięcie okna przy końcu gry mogło puścić zatrzymany czas.

Poprawiono po obejrzeniu gry:
- Raport z wyprawy zasłaniał wiadomości. Stoi teraz pod celem misji, a przy zdarzeniu obok niego, pod wiadomościami.
- Napis „Powrót za 57s” zawijał się na przycisku.
- Posąg, piernikowy ludek i lizakowa lampka stały tyłem do kamery.

Zostawiono:
- Stwór odcięty zawałem od bramy odpada z drużyny bez ostrzeżenia, więc prognoza bywa wtedy zbyt dobra.

Sprawdzono: cały zestaw testów (dwa nowe: połowa wieści ze Strażnicy, zapis w chwili straty), build WebGL i próba w przeglądarce w obu wyglądach.
