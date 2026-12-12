# g13-zapytania-s25 · B-131 · Rozróżnienie awarii i pustego wyniku

propozycja narzędzia · S (WORKING_VALUE). Zakres pomocniczy z BACKLOG-S21. Stan pierwotnej luki UNVERIFIED. Nie otwieraj ponownie B-131. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `tools/refs/open_sources.py`.
W fetch_text_source po wyczerpaniu prób błąd trafia tylko do logu. Dodaj maszynowe zestawienie wyniku per zapytanie w katalogu raportu. Zachowaj kontrakt zwracanych danych i retry z refs_common.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_zapytania.py`
- `tools/refs/open_sources.py`

## Odbiór
Atrapa po błędzie 504, pustej odpowiedzi i poprawnym wyniku daje trzy różne stany. Kolejne zapytanie działa, a raport nie zawiera adresów ani nagłówków. Nie rozstrzygaj licencji.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_zapytania.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-131. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-zapytania-s25/WYNIKI.md. Bez push i scalania.

