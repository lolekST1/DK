# Wcielenie, kursor, cel misji i wiadomości (2026-12-28)

Poprawione:
- Wcielenie przyjmowało tylko `CreatureAI`; teraz `IPossessable`, więc także chochlika. Ręce i broń widać z pierwszej osoby.
- Esc nie kończył wcielenia: przeglądarka zabiera ten klawisz, żeby uwolnić mysz, a `WebGLInput.stickyCursorLock`
  (domyślnie `true`) trzymał `Cursor.lockState` na `Locked`. Ustawione na `false` w `PossessionView`.
- Łapa chowała się za okienkami, bo interfejs rysuje się nad lochem; przy oknie zastępuje ją strzałka.
- Cel misji ma stały panel, a wiadomości zostają u góry i po kliknięciu prowadzą na miejsce.
- Chochliki bronią serca w ostateczności. Roboty (3 partie na strategię) kończą tak samo jak przed zmianą.

Sprawdzone: testy bez Unity, build WebGL w przeglądarce (szczegóły w raporcie z sesji).
Nie dało się sprawdzić: prawdziwego przechwycenia myszy w panelu przeglądarki (jest odrzucane), więc utrata
blokady była symulowana zdarzeniem `pointerlockchange`.
