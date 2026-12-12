# g13-kadry-s25 · B-125 · Duplikaty zdjęć nawierzchni

propozycja narzędzia · S (WORKING_VALUE). Zakres pomocniczy z BACKLOG-S21. Stan pierwotnej luki UNVERIFIED. Nie otwieraj ponownie B-125. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `research/mistral/p2-surfaces-2/manifest.csv`.
Napisz lokalną kontrolę manifestu M52 z grupowaniem plików po SHA256. Wskaż identyfikatory oraz różne oznaczenia poziome przypisane tym samym bajtom.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_kadry.py`
- `tools/refs/wave13_kadry.py`

## Odbiór
Dwie kopie pod różnymi nazwami tworzą jedną grupę, inne bajty osobną. Brak pliku zgłaszaj osobno. Nie orzekaj poprawności etykiety z hasza.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_kadry.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-125. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-kadry-s25/WYNIKI.md. Bez push i scalania.

