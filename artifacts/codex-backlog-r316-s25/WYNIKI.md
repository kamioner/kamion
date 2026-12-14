# Backlog S25 · codex-backlog-r316-s25

## TOP-20 do zlecenia (runda 316)

Baza 2dce606d8, git merge main bez zmian. Cztery niezależne propozycje, miejsca 5–20 wolne jak w rundzie 315. Priorytety i nakład WORKING_VALUE. Modyfikowano wejścia prób, nie stwierdzono takich błędów w danych produkcyjnych.

| Miejsce | ID | Priorytet | Plik | Pomiar i kryterium odbioru |
|---|---|---|---|---|
| 1 | B-1025 | P2 · S | scripts/export-bialystok-seams.py | Dopisanie drugiego klucza candidates z pustą listą do kopii planu zmieniło 49 styków w 0. Przy dekodowaniu JSON odrzucić powtórzone klucze przed eksportem, podać plik i nazwę klucza. Sprawdzić obie kolejności, zachować wcześniejszy CSV. Pojedyncze candidates nadal może być puste. B-1001 dotyczy ID wewnątrz list. |
| 2 | B-1023 | P2 · S | scripts/export-region-catalog.py | sync_city dla Bagnówki przy 4 kolumnach zachowuje opis, przy 5 polach pod 4 nagłówkami z tekstu „opis,druga czesc” pozostaje „opis”. W city_menu odrzucić nadmiarowe pola wiersza kandydata z nazwą CSV, numerem linii i ID przed zmianą katalogu. Zachować cały opis z przecinkiem w cudzysłowie. B-1019 dotyczy nagłówka. |
| 3 | B-1024 | P3 · S | tools/worldgen/streaming/route_links.py | build dla dwóch korytarzy a,b oraz a,a zwraca po dwa wpisy, liczba unikalnych ID spada z 2 do 1. Sprawdzić unikalność ID korytarzy przed eksportem, zgłosić ID i oba indeksy. Zachować możliwość odwiedzania tego samego kafla. Próba bez linków z podstawionym load_tiles. |
| 4 | B-1026 | P3 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Test-RawPath przyjmuje test.zip, odrzuca końcowy plus, przyjmuje końcowy LF. Wymagać ścisłego końca tekstu (\z) i odrzucić LF oraz CRLF przed wyszukaniem pliku. Zachować poprawną ścieżkę. Badano funkcję, wpływ na pełny CheckOnly UNVERIFIED. |

## Izolacja testów

W tests/gis/test_world_roads.py dla cache utworzonego przez symulowany build funkcja _restore wywołała 1 unlink, 0 write_bytes. Dla usuniętego cache wywołała 0 unlink, 1 mkdir i 1 write_bytes. Ścieżka po rozwinięciu junction prowadzi do głównego repo. Wszystkie te operacje przechwycono. Bez fixture world i bez rzeczywistej zmiany cache. To dalsze przypadki B-1002, bez nowego ID. Lider powinien odizolować fixture przed jej uruchomieniem i zlecić B-1025 jako pierwsze z nowych zadań.

## Dowody i odtworzenie z katalogu worktree

[Pomiar](pomiar.txt) · [Próby Python](proba.py) · [Próba PowerShell](stage.ps1) · [Ochrona zapisów](guard.py) · [Log budżetów](pytest.log). Jeden przebieg kontrolny, 77 zaliczonych w 89,51 s, 8 junctions. Bez zmian generatora, BACKLOG-S21.md i danych. Bez Unity, build_world, visual-qa i PNG. Zmienione pliki to STATUS.md oraz ten raport i pięć podlinkowanych plików.

~~~powershell
$w='artifacts/codex-backlog-r316-s25'
$py='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONIOENCODING='ascii:backslashreplace'
cmd /c $py -B $w/proba.py
pwsh -NoProfile -File $w/stage.ps1
cmd /c $py -B $w/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
