# Backlog S25 · codex-backlog-r309-s25

## TOP-20 do zlecenia (runda 307)

Jedna potwierdzona luka. Numer rundy zgodny ze zleceniem, choć raport r308 również używa 307. B-996 zamknięte przez 1e8eaf126 i 8a96a2017.

### Propozycja wiersza do BACKLOG-S21

| ID | Zadanie | Plik | Priorytet i rozmiar (WORKING_VALUE) | Stan |
|---|---|---|---|---|
| B-997 | Przed rejestracją miasta sprawdzić, czy world_manifest.json jest obiektem JSON z region równym ID kandydata. | scripts/export-region-catalog.py | P2 · S | Odtworzone offline, do zlecenia |

W sync_city (wiersze 238–265 na 120249e5a) wystarcza istnienie i niezerowy rozmiar pliku. Po skopiowaniu manifestu Bojar do katalogu Bagnówki funkcja usuwa Bagnówkę z kolejki i wpisuje ją do obu list aktywnych w pamięci. Wynik dotyczy funkcji, bez zapisu katalogu przez pełne CLI.

## Dowód przed i po wywołaniu

W każdej próbie start to 0 aktywnych w katalogu, 0 aktywnych w wariancie i 1 kandydat. Atrapy obu scen są identyczne. Kontrola zgodna zmienia tylko pole region na bialystok-bagnowka, bez weryfikacji geometrii.

| Manifest | Po wywołaniu (katalog / wariant / kolejka) | Oczekiwane po poprawce |
|---|---|---|
| zgodne ID | 1 / 1 / 0 | 1 / 1 / 0 |
| bialystok-bojary | 1 / 1 / 0 | 0 / 0 / 1 |
| {} | 1 / 1 / 0 | 0 / 0 / 1 |
| urwany JSON | 1 / 1 / 0 | 0 / 0 / 1 |
| zero bajtów | 0 / 0 / 1 | 0 / 0 / 1 |

Dziś przechodzą 3 z 4 błędnych wejść. Cel to 0 z 4. Przy błędzie wymagaj przerwania przed zapisem obu plików i komunikatu z ID oraz przyczyną. Nie wprowadzaj wyjątku dla pustego obiektu. Lider powinien skoordynować zmianę atrapy w tests/gis/test_bialystok_full.py (test_city_registration_requires_manifest_and_both_scenes zapisuje {} także jako poprawny manifest). Sama zmiana eksportera złamie ten test.

## Weryfikacja i przekazanie

Przeszukano 299 raportów r10–r308, BACKLOG-S21, HANDOVER i raporty zadań pod kątem rejestracji miasta. Raport codex-bialystok-integ-s25 opisuje 25 oczekujących kandydatów. Nie znaleziono wcześniejszego zgłoszenia kontroli tożsamości manifestu w sync_city.

Z katalogu worktree można powtórzyć pomiar i testy poleceniami

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-backlog-r309-s25/proba.py
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

79 testów przeszło w 107,74 s. Zmienione pliki to STATUS.md oraz w artifacts/codex-backlog-r309-s25 ten WYNIKI.md, [proba.py](proba.py), [pomiar.txt](pomiar.txt) i [pytest.log](pytest.log).

Bez poprawki produkcyjnej, zmian backlogu i danych świata. Unity nie uruchamiano zgodnie ze zleceniem. Brak zmian obrazu i PNG przed/po. Kafle do odświeżenia — żadne. Po wdrożeniu i rzeczywistym odbiorze kandydata lider może sprawdzić w Unity, czy tylko poprawnie zarejestrowany region pojawia się raz w menu i otwiera właściwą scenę.
