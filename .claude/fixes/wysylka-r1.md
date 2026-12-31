# Wysyłka raportów, runda 1

Recenzja: `code-reviewer`, poprawki poziomu `sonnet`.

**Poprawione**
- Partia grana w cukierkowym wyglądzie, zapisana i wczytana w zwykłym, mogła zostać wysłana. Znacznik `Sendable` jest teraz w `PlayLogData`, więc przechodzi przez zapis; starsze zapisy też nie są wysyłane.
- Pytanie o zgodę wymienia także język, rozmiar okna i płynność gry.
- Próg 20 s liczy się od wczytania, a nie od początku partii.
- Pytanie nie pojawia się na cukierkowym ekranie tytułowym.
- README wymienia wszystkie trzy chwile wysyłki, a workflow n8n ma wyłączony zapis postępu.

**Zostawione**
- `sendBeacon` przyjmuje około 64 KB. Zwykły raport ma 1–5 KB, a przekroczyć limit może tylko bardzo długa gra bez końca.
- Kto zamknie kartę w pierwszej minucie, może nie zostawić raportu.
- Limit 300 dziennie liczy wysyłki, nie partie, i przy jednoczesnych zgłoszeniach może się lekko przekroczyć.

**Sprawdzone**
- Wszystkie testy z `run.ps1`, `Tools/n8n/check.mjs` i przejście gry w Edge z podstawionym odbiornikiem.
- Niesprawdzone: prawdziwy n8n, Firefox, Safari.
