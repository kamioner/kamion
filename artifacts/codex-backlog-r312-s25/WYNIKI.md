# Backlog S25 · codex-backlog-r312-s25

## TOP-20 do zlecenia (runda 312)

Baza 677ac1b29. Cztery odtworzone propozycje, każda w innym pliku. Miejsca 5–20 wolne jak w formule rundy 311. Kolejność i rozmiary to WORKING_VALUE. Próby zmieniają wejście, nie kod produkcyjny. Kryteria odbioru dotyczą przyszłych poprawek.

| ID | Priorytet | Plik | Zadanie i odbiór |
|---|---|---|---|
| B-1010 | P2 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Przy wyborze arkusza porównać product z manifestu z wymaganym NMT albo ORTO. Przy braku lub niezgodności przerwać przed kopiowaniem także w CheckOnly, podać ID i oczekiwany produkt. Zachować kontrolę pinu. |
| B-1007 | P2 · S | scripts/export-region-catalog.py | W sync_city sprawdzić etap kandydata przed przypisaniem grupy. Dla Bagnówki przyjąć 0, odrzucić -1 i 4 z ID i wartością. Zachować etap 4 dla właściwych kafli DW676. |
| B-1008 | P2 · S | tools/worldgen/streaming/route_links.py | Sprawdzać elementy paths także przy braku par sąsiadów. Odrzucić null i nieistniejący link na jedynym obecnym kaflu z ID korytarza i numerem wizyty. Dopuścić istniejącą trasę. Zachować raportowanie brakujących kafli osobno. |
| B-1009 | P3 · S | scripts/export-bialystok-seams.py | Przed generowaniem par wymagać skończonych granic i xmin < xmax oraz ymin < ymax. Błąd ma wskazać ID i nie zmieniać CSV. Dla prawidłowych danych zachować 49 wierszy. |

### Dowody offline

[Log prób](pomiar.txt) · [Python](proba.py) · [PowerShell](stage.ps1)

- B-1010. Oryginalna pętla wyboru z podstawionym Read-Manifest i syntetycznymi pinami. Zmiana wyłącznie deklaracji NMT na ORTO daje nadal 2 z 2 rekordów. Próba kończy się przed kontrolą plików i SHA. Nie dowodzi błędu w rzeczywistych paczkach.
- B-1007. Ten sam wpis menu z etapem 0 trafia do grupy Białystok. Zarówno -1, jak i 4 przenoszą go do DW676 bez wyjątku.
- B-1008. Dla jednej wizyty i pustego katalogu tras wartości route, link:absent i null dały identyczny wynik z jedną wizytą, bez braków i bez styków. Kontrola długości listy przechodzi, pętla par nie wykonuje się.
- B-1009. Zamiana miejscami granic X w pamięci dla Bagnówki zmniejsza wynik z 49 do 45, a udział kafla z 4 do 0. To test odporności na uszkodzoną definicję. Bieżące granice są poprawne.

### Zapisy testów i budżety

W tests/gis/test_world_roads.py ścieżka cache z _side_effect_paths po rozwinięciu junction prowadzi do głównego repo. Przy syntetycznych migawkach _restore wywołał raz write_bytes dla istniejącego cache, a dla nowego raz unlink. Obie operacje przechwycono atrapami. To dodatkowy dowód B-1002 z r311. Nie potwierdzono drugiego niezależnego przypadku w sprawdzonym zakresie.

[Pytest](pytest.log) z [blokadą operacji Pythona](guard.py) rozszerzoną względem r311 o generated. 76/77 PASS, brak komunikatów BLOCK. Jak w r311 nie przeszedł test_base_m_is_the_measured_median w test_typology_0238.py. Dla 57 969 próbek mediana 1,37 m przy BASE_M 1,50 m daje 0,13 m różnicy wobec wymogu poniżej 0,10 m. Pozostałe trzy zestawy zielone.

### Odtworzenie w worktree

~~~powershell
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$d = 'artifacts/codex-backlog-r312-s25'
$env:KAMION_OFFLINE = '1'
$env:PYTHONIOENCODING = 'ascii:backslashreplace'
cmd /c $py -B $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $py -B $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md oraz WYNIKI.md, proba.py, stage.ps1, guard.py, pomiar.txt i pytest.log w katalogu rundy. Bez edycji BACKLOG-S21, wdrażania poprawek, Unity, visual-qa i PNG. Liderowi zalecam najpierw izolację B-1002, następnie B-1010 i osobną weryfikację mediany przed integracją.
