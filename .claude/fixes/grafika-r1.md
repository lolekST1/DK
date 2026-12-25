# Recenzja nowej grafiki, runda 1

Poprawione:
1. Przeciąganie trwało dalej po puszczeniu przycisku poza mapą (`PlayerTools`).
2. Serce stało w rogu mapy (0,0,0), więc Lord patrzył w bok, a iskry leciały w rogu (`GameBootstrap`).
3. Zaznaczanie w ciemności zdradzało ukryte jaskinie: niewidziana jaskinia przyjmuje teraz pozorny znacznik (`Exploration.SetFalseMark`).
4. Pierwszy poziom treningu nie miał znacznika (`ActorView`, `Stagehand`).
5. Kolory iskier jaśniejsze niż biel były obcinane (`Fx.Boost`).
6. Szarpnięcie przy podnoszeniu, bicie rozbitego serca, skaczące głowy, wspólny dom przywołanych impów.

Z testu w przeglądarce:
7. Puste ikony w WebGL: shader odwoływał się do mapy cieni, której jeszcze nie było. Ikony mają własny wariant `DK_STUDIO`.
8. Dłoń chowała się w skale, gdy kursor stał nad ścianą za wykopanym polem (`PlayerTools`).

Sprawdzone: testy logiki, edytor (rajd, zaklęcie, pasek serca), build w przeglądarce (menu, kopanie, podnoszenie impa). Punkty 1, 3 i 6 sprawdzone tylko w kodzie, bez automatycznego testu.

Nie wyszło: pomiar płynności w przeglądarce. Panel był ukryty i ograniczał klatki także bez rysowania czegokolwiek.

Świadomie zostawione: drobne alokacje co klatkę i jedna siatka podłogi na restart (uwagi „Deferred” recenzenta).
