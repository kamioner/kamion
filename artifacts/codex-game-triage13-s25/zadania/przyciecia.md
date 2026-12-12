# g13-przyciecia-s25 · B-252 · Brak danych o procesorze podczas przycięcia

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-252. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `tools/pcperf/tests/test_pacing_attribution.py`.
Dodaj test przejścia od prawidłowej próbki przez brak obciążenia innych procesów do prawidłowego zera. Powtórz z niezależnym sygnałem zakłócenia.

Do zapisu poza własnym STATUS.md i dowodami
- `tools/pcperf/tests/test_wave13_przyciecia.py`

## Odbiór
Brak odczytu bez innych sygnałów nie daje clean. Jawne zero może dać clean. Niezależny alarm zachowuje klasyfikację zakłócenia.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/pcperf/tests/test_wave13_przyciecia.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-252. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-przyciecia-s25/WYNIKI.md. Bez push i scalania.

