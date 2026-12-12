# g13-klatki-s25 · B-148 · Uszkodzona próbka na brzegu okna

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-148. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `tools/pcperf/tests/test_pc_metrics.py`.
Dodaj test macierzy niepoprawnych czasów w pierwszym i ostatnim wierszu okna przez publiczną ścieżkę walidacji. Uwzględnij powtórzenie czasu na granicy.

Do zapisu poza własnym STATUS.md i dowodami
- `tools/pcperf/tests/test_wave13_klatki.py`

## Odbiór
NaN, nieskończoność i czas niedodatni w oknie wykluczają zaliczenie. Poprawna próbka kontrolna zachowuje wynik. Zweryfikuj komunikat przyczyny.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/pcperf/tests/test_wave13_klatki.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-148. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-klatki-s25/WYNIKI.md. Bez push i scalania.

