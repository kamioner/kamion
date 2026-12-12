# g13-lustra-s25 · B-122 · Identyfikacja wersji źródeł o lusterkach

propozycja narzędzia · S (WORKING_VALUE). Zakres pomocniczy z BACKLOG-S21. Stan pierwotnej luki UNVERIFIED. Nie otwieraj ponownie B-122. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `research/mistral/p4-truck-regulations/manifest.csv`.
Zbuduj indeks wierszy R46 według wersji i typu urządzenia. Rozdziel CMS od luster klas II i IV. Wyprowadź wiersze o nieustalonej wersji do osobnej listy.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_lustra.py`
- `tools/refs/wave13_lustra.py`

## Odbiór
Na syntetycznych rekordach CMS nie potwierdza klasy IV. Brak wersji zachowuje ID w raporcie jako UNVERIFIED. Bez interpretacji prawa i zmian wymiarów.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_lustra.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-122. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-lustra-s25/WYNIKI.md. Bez push i scalania.

