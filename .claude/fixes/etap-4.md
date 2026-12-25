# Etap 4, runda 1 poprawek po recenzji

Poprawione:
- Skała odcięta jeziorem albo granitem nie wstrzymuje już kopania rywala (po rozejmie stał bez pracy na 3 z 300 ziaren).
- Rywal nie przeszukuje co sekundę całej mapy, gdy w zasięgu nie ma złota; próbuje co 10 sekund.
- Kopacze rywala muszą rozkuć drzwi gracza, a nie przechodzą przez nie.
- Stwór strzelający z daleka, w którego wcielił się gracz, znów wypuszcza widoczny pocisk.
- Śpiący albo ginący stwór rywala nie pyli w nieodkrytej części mapy.
- Wpis w `decisions.md` o tym, kto sam atakuje serce, zgadza się z kodem: czekają tylko stwory rywala.

Znalezione w przeglądarce i poprawione:
- Odmowa przechwycenia myszy przy wcieleniu wyświetlała graczowi okno z błędem Unity.
- Opis wcielenia nie mieścił się w ramce podpowiedzi.
- Ostrzeżenie o tunelu rywala zasłaniał komunikat o pełnych skarbcach.
- W skórze stwora dało się patrzeć w czarną pustkę nad skałą.

Co nie wyszło od razu: pierwszy test zaciętego kopania zakładał wieczny rozejm, a wtedy rywal uczciwie wybiera
całe złoto ze swojej połowy (ok. 6. minuty) i staje. Test sprawdza teraz chwilę po rozejmie; bez poprawki nie przechodzi.

Nieruszone: sprzedaż ostatniego wolnego pola więzienia zostawia strażnika bez miejsca; stwór zabity w chwili
wcielenia może zadać jeszcze jeden cios; na części ziaren rywalowi przed końcem rozejmu brakuje złota na wypłatę.

Sprawdzone: testy bez Unity razem z wojną, roboty na Dwóch Tronach (bierny 0 z 4, rozsądne plany po 3 z 4, na Bezlitosnym 9 z 12),
obie drogi kampanii, w buildzie WebGL ekran tytułowy, więzienie, wcielenie, rywal, mgła i oba zakończenia.
Niesprawdzone: rywal na poziomie Leniwy, dźwięki, płynność na zwykłym laptopie, próba z żywymi graczami.
