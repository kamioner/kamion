# Backlog S25 · codex-backlog-r314-s25

## TOP-20 do zlecenia (runda 314)

Baza c66324cee po git merge main (fast-forward). Cztery propozycje, miejsca 5–20 wolne. Priorytety i rozmiary WORKING_VALUE. Zmieniano wejścia w pamięci. Wyniki opisują walidację, nie stan produkcyjnych danych.

| ID | Priorytet | Plik | Zadanie i odbiór |
|---|---|---|---|
| B-1018 | P2 · M | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Przed doborem plików porównać pary produkt i godło z niezależnym zatwierdzonym wykazem kafla, także w CheckOnly. Wskazać brakujące godła. Na Bagnówce usunąć kolejno każdy z pięciu arkuszy i wymagać błędu. Zachować pełny zestaw. |
| B-1015 | P2 · S | scripts/export-region-catalog.py | W sync_city odrzucić powtórzenie ID w variant.candidates przed zmianą katalogu. Podać ID i oba indeksy. Test z jednym poprawnym wierszem menu i dwoma wpisami planu. |
| B-1017 | P3 · S | scripts/export-bialystok-seams.py | Przed łączeniem regions i candidates wymagać dwóch list identyfikatorów. Odrzucić tekst, null i brak pola z nazwą pola, zachować dotychczasowy CSV. Dopuścić pustą listę kandydatów. |
| B-1016 | P3 · S | tools/worldgen/streaming/route_links.py | W corridor wymagać niepustej listy tiles. Dla pustej listy zgłosić ValueError z ID korytarza. Zachować pojedynczą wizytę i diagnostykę brakujących kafli dla niepustej trasy. |

## Pomiary przed i po zmianie wejścia

[Próby Python](proba.py) · [Próba PowerShell](stage.ps1) · [Wyniki](pomiar.txt)

- B-1018. Oryginalna pętla wyboru z rzeczywistymi pinami i manifestami zwróciła 5 plików dla 3 NMT i 2 ORTO, następnie 3 dla 1 NMT i 2 ORTO. Dopiero 0 NMT wywołało błąd. Badano wybór arkuszy, bez kopiowania i pełnego CheckOnly. B-1014 dotyczy paczek powiatowych.
- B-1015. Jeden wpis planu dał jednego kandydata, dwa identyczne dały dwóch. Menu pozostało bez zmian. B-1004 dotyczy duplikatu w CSV menu.
- B-1017. Plan z 25 kandydatami dał 49 styków, w tym 4 Bagnówki. Pusta lista kandydatów dała 0. Po zastąpieniu obu list pustymi napisami również 0 bez wyjątku. export_csv otwiera plik po zebraniu wierszy, więc grozi pozostawienie samego nagłówka. Nie nadpisywano CSV. Pierwszą próbę konfliktu ID wyłączono jako B-1001.
- B-1016. Zmiana liczby wizyt z 1 na 0 pozostawiła 0 braków i 0 styków bez błędu. Sprawdzono funkcję corridor bez paths.

## Izolacja testów i budżety

W tests/gis/test_world_roads.py ścieżka cache po rozwiązaniu junction prowadzi do głównego repo. Dla pliku nieobecnego przed budową i zgodnego z migawką po budowie atrapa przechwyciła 1 unlink, po symulacji równoległej zmiany 0. W obu przypadkach 0 write_bytes. To wariant B-1002. Nie wykonano operacji na cache. Wyszukanie build_world.build i far_field_gis_cache w tests wskazało też odczyt w test_far_field_boundary.py. Nie potwierdzono nowego niezależnego zapisu.

[Log pytest](pytest.log) · [Ochrona zapisów](guard.py). 77 zaliczonych, 0 błędów, 129,47 s, 8 junctions. Bez zmian generatora, więc jeden pomiar kontrolny.

~~~powershell
$d = 'artifacts/codex-backlog-r314-s25'
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONIOENCODING = 'ascii:backslashreplace'
cmd /c $py -B $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $py -B $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md i sześć plików rundy (raport oraz pięć podlinkowanych dowodów). Bez zmian BACKLOG-S21.md, kodu produkcyjnego i danych. Bez Unity, build_world, visual-qa i PNG zgodnie z zakresem offline. Lider powinien ustalić źródło wykazu arkuszy dla B-1018 i odizolować B-1002 przed uruchomieniem test_world_roads.
