# Kontrola rytmu oznakowania · B-012 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/gis/test_markings_pl_standards.py`. Źródło zakresu — [B-012](../pula.txt).

Zbuduj kontrolę parametryczną dla P-3a, P-5 i P-6. Podmień w kopii długość kreski z przerwą przy zachowanym okresie.

## Odbiór

Każda zamiana zostaje wykryta osobno z kodem linii. Oryginał przechodzi według tabeli z repo.

Zapis wyłącznie w `tests/gis/test_regression_012.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_012.py
```
Zachowaj wynik i log w artifacts/codex-g14-linie-s25/ oraz podaj nazwę nowego testu.
