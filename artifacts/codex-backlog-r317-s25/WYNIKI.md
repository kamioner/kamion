# Backlog S25 · codex-backlog-r317-s25

## TOP-20 do zlecenia (runda 317)

Baza 1c6849a17 po git merge main bez zmian. Cztery niezależne zlecenia, miejsca 5–20 wolne jak w rundzie 316. Priorytety i nakład WORKING_VALUE. Próby na zmienionych wejściach pokazują luki walidacji. Nie stwierdzono takich błędów w danych produkcyjnych.

| Miejsce | ID | Priorytet | Plik | Pomiar i kryterium odbioru |
|---|---|---|---|---|
| 1 | B-1028 | P2 · S | tools/worldgen/streaming/route_links.py | build z podstawionymi load_tiles i lane_path eksportuje końce X=10 i X=20 pod ID a,b oraz a,a. Liczba unikalnych ID spada z 2 do 1. Odwołanie link:a wybiera pierwszy pasujący wpis. Przed filtrowaniem kafli odrzucić duplikat w links, podać ID i oba indeksy. Sprawdzić obie kolejności i różne kafle. B-1024 obejmuje wyłącznie corridors. |
| 2 | B-1029 | P2 · S | scripts/export-bialystok-seams.py | Przy 49 stykach pusty plik grafu Bagnówki daje 4 wskazania missing_graphs. Każdy z wariantów null, {} i [] daje 0. Po dekodowaniu wymagać obiektu z listami nodes i edges. Błąd ma wskazać kafel i plik, zachować istniejący CSV. Zachować obsługę pliku pustego. B-1013 dotyczy składni JSON. |
| 3 | B-1027 | P2 · S | scripts/export-region-catalog.py | W sync_city po usunięciu zamykającego cudzysłowu opis Bagnówki pochłonął cały następny wiersz inny,0,B,tekst spoza pending. W city_menu użyć ścisłego czytnika CSV, zgłosić plik i linię przed modyfikacją katalogu. Zachować poprawnie cytowany opis wielowierszowy. Liczba pól pozostaje równa 4, więc kontrola B-1023 nie pomaga. |
| 4 | B-1030 | P3 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Dla bialystok-starosielce-klepacze gałąź nmt_fallback_manifest zwróciła 1 plik przy zgodnym region i 1 po podmianie samego region na monki. Dla tego regionalnego manifestu wymagać zgodności region z kaflem, zgłosić obie wartości przed doborem plików także w CheckOnly. Zachować poprawny pin. Badano wyodrębniony blok, pełny CheckOnly UNVERIFIED. |

## Izolacja testów

W tests/gis/test_world_roads.py ścieżka cache po rozwinięciu junction prowadzi do głównego repo. Dla stanu pozostawionego przez symulowany build funkcja _restore próbowała raz wywołać write_bytes. Po zmianie przez inny proces było 0 zapisów i ostrzeżenie. Obie próby bez unlink. Operacje przechwycone, bez uruchamiania fixture world. To B-1002 z rundy 311. Nie potwierdzono drugiego niezależnego przypadku. Lider powinien odizolować fixture przed uruchomieniem, a z nowych zadań zlecić najpierw B-1028.

## Odtworzenie offline

Z katalogu worktree w PowerShell. Dowody w pomiar.txt oraz pytest.log. Cztery zestawy budżetowe dały 77 passed w 93,02 s, 8 junction, brak BLOCK. Bez Unity, build_world, zmian wizualnych i zmian BACKLOG-S21.md. Skrypty diagnostyczne odtwarzają stan przed naprawą. Wynik po naprawie pozostaje UNVERIFIED.

~~~powershell
$d = 'artifacts/codex-backlog-r317-s25'
$wg = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
cmd /c $wg $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $wg $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
