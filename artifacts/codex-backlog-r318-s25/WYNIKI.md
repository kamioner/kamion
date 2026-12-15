# Backlog S25 · codex-backlog-r318-s25

## TOP-20 do zlecenia (runda 318)

Baza 625905a21, git merge main bez zmian. Miejsca 5–20 wolne zgodnie z praktyką rundy 317. Priorytety i nakład WORKING_VALUE. Próby offline na celowo zmienionych wejściach. Nie ustalono, czy takie dane występują w produkcji.

| Miejsce | ID | Priorytet | Plik | Pomiar i kryterium odbioru |
|---|---|---|---|---|
| 1 | B-1032 | P2 · S | tools/worldgen/streaming/route_links.py | build zwraca dwa linki z końcami X=10 i 20 zarówno dla a,b jak i po zamianie b na null lub dwie spacje. W _require_unique_ids wymagać tekstowego ID z treścią przed filtrowaniem kafli. Błąd ma wskazać links[1]. Sprawdzić również brak pola i zachować poprawne ID. Podstawiono load_tiles i lane_path. |
| 2 | B-1034 | P2 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Dla Starosielc-Klepacz zgodny pin NMT daje 1 plik. Po zmianie tylko wewnętrznego id manifestu na monki nadal 1. Przed zwrotem files wymagać dokładnej zgodności id z nmt_fallback_manifest. Zgłosić oczekiwane i odczytane ID także w CheckOnly. B-1030 sprawdza region. Badano blok zapasowego NMT, pełny CheckOnly UNVERIFIED. |
| 3 | B-1033 | P2 · S | scripts/export-bialystok-seams.py | Graf Bagnówki z listami nodes i edges daje 49 styków i 0 wskazań braku grafu kafla. Podwójne nodes w kolejności null, lista daje ten sam wynik, odwrotna kolejność kończy się ValueError. Odrzucić powtórzone nodes lub edges w obu kolejnościach przed zapisem CSV. Podać kafel, plik i klucz. B-1025 obejmuje plan. |
| 4 | B-1031 | P3 · S | scripts/export-region-catalog.py | sync_city z czterema nagłówkami zwraca opis Bagnówki. Po usunięciu kolumny description wraz z wartością zgłasza surowy KeyError bez nazwy pliku. W city_menu sprawdzić komplet id, stage, label, description przed odczytem wierszy. Zgłosić SystemExit z nazwą CSV i brakującymi kolumnami, zachować katalog oraz dowolną kolejność kolumn. |

## Testy i izolacja

Budżety przed próbami 77 passed w 146,21 s. Po próbach test izolacji 1 passed w 8,33 s. Oba uruchomienia wykryły 8 junction i 0 BLOCK. W rundzie 317 B-1002 wykazało próbę przywrócenia cache w głównym repo. Obecnie fixture world w tests/gis/test_world_roads.py kieruje 7/7 sprawdzonych ścieżek do katalogu tymczasowego. Zastąpiono kopiowanie i build atrapami. Brak nowego potwierdzonego zapisu do main. Kontrola obejmuje operacje Pythona w badanym procesie, nie wszystkie testy i procesy potomne.

Zmiany obejmują STATUS.md oraz pliki tej rundy wymienione poniżej i WYNIKI.md. Bez zmian BACKLOG-S21.md, kodu produktu, Unity, build_world i renderów. Wyniki po naprawach UNVERIFIED. Lider może zlecić najpierw B-1032 i porównać wynik z pomiar.txt.

## Odtworzenie z katalogu worktree w PowerShell

~~~powershell
$d = 'artifacts/codex-backlog-r318-s25'
$wg = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
cmd /c $wg $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $wg $d/guard.py -s $d/izolacja.py
cmd /c $wg $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Dowody w pomiar.txt, izolacja.log i pytest.log.
