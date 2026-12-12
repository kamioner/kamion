# g13-elewacje-s25 · B-126 · Bilans przyjętych referencji zabudowy

propozycja narzędzia · S (WORKING_VALUE). Zakres pomocniczy z BACKLOG-S21. Stan pierwotnej luki UNVERIFIED. Nie otwieraj ponownie B-126. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `research/mistral/p3-buildings-2/manifest.csv`.
Dodaj licznik unikalnych przyjętych kadrów M53 z listą wykluczeń według erraty. Jeśli statusu nie ma w CSV, przyjmij osobną jawną listę decyzji po ID.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_elewacje.py`
- `tools/refs/wave13_elewacje.py`

## Odbiór
Duplikat, odrzucenie i brak decyzji nie zwiększają wyniku. Pokaż różnicę do celu 30 z B-126 i sprawdź przypadek osiągnięcia celu. Bez zmian źródeł.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_elewacje.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-126. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-elewacje-s25/WYNIKI.md. Bez push i scalania.

