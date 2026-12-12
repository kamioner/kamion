# g13-lampy-s25 · B-128 · Spójność opisów lamp zestawu

propozycja narzędzia · S (WORKING_VALUE). Zakres pomocniczy z BACKLOG-S21. Stan pierwotnej luki UNVERIFIED. Nie otwieraj ponownie B-128. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `research/mistral/p16-truck-lamps/manifest.csv`.
Dodaj walidator wierszy zdjęć M59. Przyjmij listę wycofanych tez per ID na podstawie erraty. Sprawdzaj zarówno wartość, jak i opis_co_widać.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_lampy.py`
- `tools/refs/wave13_lampy.py`

## Odbiór
Stary opis w jednej kolumnie wskazuje ID i kolumnę, zgodny rekord przechodzi. Pomiń wiersze przepisów. Porównaj z docs/reports/REVIEW-2026-11-15-s20-mistral-m59-fix.md.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_lampy.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-128. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-lampy-s25/WYNIKI.md. Bez push i scalania.

