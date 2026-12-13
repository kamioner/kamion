# Pusta atrybucja w migawce · B-238 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/gis/test_sbs_pairs.py`. Źródło zakresu — [B-238](../pula.txt).

Na tymczasowej migawce zastąp wymagane pole atrybucji spacjami i tabulatorem. Zestaw z poprawną wersją tej samej pary.

## Odbiór

Niepełna para nie trafia do publikacji. Poprawna zachowuje opis źródła. Nie pobieraj zdjęć.

Zapis wyłącznie w `tests/gis/test_regression_238.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_238.py
```
Zachowaj wynik i log w artifacts/codex-g14-zrodla-s25/ oraz podaj nazwę nowego testu.
