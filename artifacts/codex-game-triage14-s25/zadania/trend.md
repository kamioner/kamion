# Porównywalność pomiarów światła · B-237 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tools/refs/sbs_report.py`. Źródło zakresu — [B-237](../pula.txt).

Wywołaj trend_between na syntetycznej parze z jedną zgodną kamerą i drugą o zmienionej tożsamości. Odwróć kolejność rekordów.

## Odbiór

Do trendu trafia tylko zgodna para. Bez zgodnych par raport nie przedstawia braku danych jako zerowej różnicy.

Zapis wyłącznie w `tests/gis/test_regression_237.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_237.py
```
Zachowaj wynik i log w artifacts/codex-g14-trend-s25/ oraz podaj nazwę nowego testu.
