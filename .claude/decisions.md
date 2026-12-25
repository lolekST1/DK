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
