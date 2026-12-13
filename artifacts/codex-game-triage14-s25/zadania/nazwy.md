# Kolizja nazwy w paczce Windows · B-173 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `scripts/package-windows.py`. Źródło zakresu — [B-173](../pula.txt).

Zbuduj w katalogu tymczasowym wejście kolidujące z nazwą generowanego pliku wyłącznie wielkością liter. Dodaj kontrolę z takim samym basename w niezależnym podkatalogu.

## Odbiór

Kolizja zatrzymuje publikację bez naruszenia wejścia. Poprawna odrębna ścieżka przechodzi.

Zapis wyłącznie w `tests/dist/test_regression_173.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_regression_173.py
```
Zachowaj wynik i log w artifacts/codex-g14-nazwy-s25/ oraz podaj nazwę nowego testu.
