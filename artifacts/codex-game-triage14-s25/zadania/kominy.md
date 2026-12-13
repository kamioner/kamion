# Widoczność dominant przy granicy zasięgu · B-091 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/gis/test_far_field.py`. Źródło zakresu — [B-091](../pula.txt).

Obróć syntetyczny zestaw punktów o tym samym promieniu wokół obserwatora. Zastosuj skrót perspektywiczny z testu Low.

## Odbiór

Zachowaj azymut i tę samą odległość wynikową dla wszystkich kierunków w tolerancji testu. Sprawdź limit Low.

Zapis wyłącznie w `tests/gis/test_regression_091.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_091.py
```
Zachowaj wynik i log w artifacts/codex-g14-kominy-s25/ oraz podaj nazwę nowego testu.
