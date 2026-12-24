# Rejestr rozstrzygnięć

data | decyzja | uzasadnienie | jak cofnąć
--- | --- | --- | ---
2026-12-25 | Rysowanie wydzielone z klas logiki do `Assets/Scripts/View/` | reguły gry da się testować bez Unity, a wygląd zmieniać bez ruszania reguł | cofnąć commit z nową grafiką
2026-12-25 | Światło pochodni liczone na CPU do tekstury zamiast świateł Unity | dziesiątki pochodni bez kosztu w WebGL | zastąpić `DungeonLight` światłami URP
2026-12-25 | HUD tylko na TextMeshPro, bez wersji zapasowych | zasoby TMP są w repo, więc zapas nigdy się nie włączał | przywrócić stary `GameHud.cs` z historii
2026-12-25 | Interfejs zostaje po angielsku | taki był dotąd | przetłumaczyć napisy w `GameHud.cs`, `GameMenu.cs`, `RunSettings.cs`
2026-12-25 | Muchy i trolle leczą się w legowisku | brak wartości `HealPerSecond` sprawiał, że zasypiały na zawsze | usunąć `HealPerSecond` w `CreatureCatalog.cs`
