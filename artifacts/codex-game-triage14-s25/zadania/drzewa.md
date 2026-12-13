# Drzewo przy dwóch jezdniach · B-004 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/gis/test_world_validator.py`. Źródło zakresu — [B-004](../pula.txt).

Na małej geometrii testowej umieść drzewo w jezdni i drugie poza nią. Odwróć kolejność segmentów i kierunek ich osi.

## Odbiór

Zbiór identyfikatorów naruszeń jest stały i zawiera tylko drzewo w jezdni. Nie korzystaj z danych regionu.

Zapis wyłącznie w `tests/gis/test_regression_004.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_004.py
```
Zachowaj wynik i log w artifacts/codex-g14-drzewa-s25/ oraz podaj nazwę nowego testu.
