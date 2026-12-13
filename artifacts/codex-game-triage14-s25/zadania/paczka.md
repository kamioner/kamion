# Ponowienie publikacji paczki lokalnej · B-171 · M (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `tests/dist/test_package_windows.py`. Źródło zakresu — [B-171](../pula.txt).

W tmp_path zasymuluj błąd zapisu manifestu po przygotowaniu ZIP. Ponów próbę z inną zawartością i tą samą nazwą.

## Odbiór

Po błędzie poprzedni komplet pozostaje bez zmian. Po ponowieniu samodzielnie obliczony SHA zgadza się z sumą i manifestem.

Zapis wyłącznie w `tests/dist/test_regression_171.py`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.


```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_regression_171.py
```
Zachowaj wynik i log w artifacts/codex-g14-paczka-s25/ oraz podaj nazwę nowego testu.
