# Rozdzielenie logów po aktualizacji · B-227 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/dist/test_collect_logs.py`. Źródło zakresu — [B-227](../pula.txt).

Utwórz dwa sztuczne logi z innymi wpisami BOOT i trzeci identyfikator kolektora. Powtórz po obcięciu początku starszego logu.

## Odbiór

FILE_BUILD pochodzi z właściwego pliku albo jawnie wskazuje brak. COLLECTOR_BUILD nie zastępuje brakującego wpisu.

Zapis wyłącznie w `tests/dist/test_regression_227.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_regression_227.py
```
Zachowaj wynik i log w artifacts/codex-g14-logi-s25/ oraz podaj nazwę nowego testu.
