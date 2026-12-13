# Backlog S25 · codex-backlog-r313-s25

## TOP-20 do zlecenia (runda 313)

Baza 245f561b3. Cztery nowe propozycje na różnych plikach. Miejsca 5–20 wolne jak w r312. Kolejność, priorytet i rozmiar to WORKING_VALUE. Pomiary pokazują reakcję na zmienione wejścia. Nie stwierdzono takich uszkodzeń w danych produkcyjnych.

| ID | Priorytet | Plik | Zadanie i odbiór |
|---|---|---|---|
| B-1012 | P2 · S | tools/worldgen/streaming/route_links.py | W corridor przed oceną styku odrzucić nieskończone współrzędne i NaN obu końców. Wskazać korytarz, wizytę i ścieżkę. W dumps wymusić poprawny JSON przed zapisem. Zachować diagnostykę skończonych odległości. |
| B-1014 | P2 · M | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Przed doborem plików sprawdzić komplet par TERYT i paczka względem niezależnej zatwierdzonej listy dla kafla, także w CheckOnly. Podać brakujące pary. Dla Bagnówki sprawdzić usunięcie każdej z sześciu pozycji osobno. Nie narzucać sześciu innym kaflom. |
| B-1013 | P3 · S | scripts/export-bialystok-seams.py | Przy ustalaniu missing_graphs rozróżnić poprawny graf i uszkodzony JSON. Dla uszkodzonego przerwać przed zapisem CSV z ID i ścieżką. Zachować obsługę pustych plików oraz 49 styków poprawnego planu. |
| B-1011 | P3 · S | scripts/export-region-catalog.py | W city_menu wykryć brak wiersza menu dla kandydata przed menu[rid]. Zakończyć z nazwą CSV i ID bez tracebacku i zmian katalogu. Zachować kontrolę duplikatów i etapów. |

### Dowody offline

[Pomiar](pomiar.txt) · [Próby Python](proba.py) · [Próba PowerShell](stage.ps1)

- B-1012. Dwa sąsiednie kafle i dwa syntetyczne linki. Dla startX drugiego linku 10 i 13 odstępy wyniosły 0 i 3 m, drugi zgłoszony. Po zmianie na NaN wynik gapM to NaN, bad_gap_m pozostaje None i do tekstu trafia niedozwolone w JSON NaN.
- B-1014. Oryginalny warunek akceptacji paczek przepuszcza 6/6 i 1/6 wpisów z planu Bagnówki, odrzuca 0/6. Badano wyłącznie warunek przed pętlą records. Nie sprawdzano kopiowania ani końcowego wyniku CheckOnly. Źródło oczekiwanego zestawu wymaga uzgodnienia z liderem.
- B-1013. W prywatnym katalogu zmiana pustego roads.graph.json Bagnówki na pojedynczy znak otwarcia obiektu zmniejsza liczbę wskazań brakującego grafu z 4 do 0 przy 49 parach w obu próbach. Status trasy pozostaje UNVERIFIED.
- B-1011. W menu z jednym wpisem powstaje jeden kandydat. Po pozostawieniu samego nagłówka funkcja zgłasza KeyError z ID. To luka diagnostyczna.

### Izolacja i budżety

[Próba B-1002](cache.py) · [Log](cache.txt). Dodatkowy wariant znanego błędu w tests/gis/test_world_roads.py. Gdy plik istniał przed budową i zniknął po niej, _restore skierował do głównego repo jedną próbę mkdir i jedną write_bytes. Obie przechwycono atrapami, unlink 0. Nie uruchamiano budowy. W tests/gis/test_far_field_boundary.py sprawdzony test prostokątów tylko czyta ten cache. Nie potwierdzono kolejnego niezależnego zapisu.

[Pytest](pytest.log) z [blokadą](guard.py) z r312. W r312 raportowano 76/77, teraz 77/77 PASS w 110,55 s, 8 junctionów, brak BLOCK. To różne bazy. Nie zmieniano testów ani progów.

### Odtworzenie z katalogu worktree

~~~powershell
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$d = 'artifacts/codex-backlog-r313-s25'
$env:KAMION_OFFLINE = '1'
cmd /c $py -B $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $py -B $d/cache.py
$env:PYTHONIOENCODING = 'ascii:backslashreplace'
cmd /c $py -B $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md i osiem plików rundy (raport oraz siedem podlinkowanych dowodów). Bez zmian BACKLOG-S21.md, kodu produkcyjnego i danych. Bez Unity, visual-qa i PNG zgodnie z zakresem offline. Liderowi zalecam izolację B-1002 przed uruchomieniem test_world_roads oraz zlecenie B-1012 jako pierwszej nowej pozycji.
