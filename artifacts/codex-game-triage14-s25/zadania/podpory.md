# Podpory obok równoległych jezdni · B-029 · M (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/gis/test_piers_vs_roads_0198.py`. Źródło zakresu — [B-029](../pula.txt).

Utwórz dwa syntetyczne ciągi pomostów, odwróć kolejność wejścia i dodaj strefę wyłączenia przy jednym ciągu.

## Odbiór

Po normalizacji kolejności oba przebiegi przypisują rzędy do tych samych pomostów. Wyłączenie nie usuwa podpór drugiej jezdni.

Zapis wyłącznie w `tests/gis/test_regression_029.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_029.py
```
Zachowaj wynik i log w artifacts/codex-g14-podpory-s25/ oraz podaj nazwę nowego testu.
