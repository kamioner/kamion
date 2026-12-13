# Bagnówka / Sowlany — odbiór offline częściowy

Gałąź tile-bialystok-bagnowka-sowlany-s25. Przed pracą w katalogu regionu był wyłącznie pin źródeł. Trzy manifesty SourceManifests były już śledzone, po odtworzeniu bez różnic. Po budowie Data/Regions/bialystok-bagnowka-sowlany zawiera dodatkowo region.yaml, build_manifest.json, terrain.json, ortho.json, roads.graph.json, buildings.geojson, route_endpoints.json, route_start.json, turn_restrictions.json i junction_checks.authored.json. Pozostałe zmiany obejmują ADR 0378, STATUS.md i niniejsze dowody.

## Odtwarzanie i lokalizacja

Z katalogu worktree w PowerShell 7, na tej rewizji, do świeżej kopii prywatnej uruchomić kolejno

~~~powershell
$rid='bialystok-bagnowka-sowlany'
$a="artifacts/$rid"
pwsh -File "$a/stage.ps1"
pwsh -File "$a/assets.ps1"
pwsh -File "$a/world.ps1"
pwsh -File "$a/qa.ps1"
$env:PYTHONUTF8='1'
Push-Location "$a/p"
& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B ../verify.py
& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B ../metrics.py
Pop-Location
~~~

CheckOnly potwierdził 13 plików, 517 356 594 B. Na C: pełny staging skryptu lidera jest zablokowany. Skopiowano zestaw CheckOnly po weryfikacji SHA do p/ pod tym raportem. Generator działał w tej izolowanej kopii w obrębie worktree. Pierwsza próba kontroli przerwana przez brak lod_policy.json (world.log), po assets.ps1 sukces (build.log). Slot zwolniony. Czasy w times.txt, build_world 829,20 s, czas samego build_region UNVERIFIED. input.sha256 i output.sha256 dotyczą p/. Wszystkie pięć plików tekstowych manifestu i R16 zgodne, SHA orto zgodne.

Zakaz zapisu do wspólnych derived i generated zachowany. Lider przed usunięciem worktree musi przejąć z p/Data/raw/derived/bialystok-bagnowka-sowlany/ 823 579 799 B poza Git oraz umieścić kopię generated/ spod raportu w katalogu regionu. KRTG w p/game, bez publikacji. Nie kopiowano poza worktree.

## Pomiary

- Bbox [783115,595199,785163,597247], kotwica [784139,596223,167.04], PL-EVRF2007-NH. NMT 2049² i ORTO 8192² po 0 braków. Graf 161 węzłów i 172 krawędzie, 475 budynków. High 64 GLB 500 821 252 B, Low 64 GLB 211 726 616 B.
- check-route 35 węzłów, eksport 1177 punktów, 2353,3 m. KRTG 0 relacji skrętu, główna składowa 146 węzłów, 15 poza zasięgiem. 5 lane_blind_end poza trasą (generated/road_consistency_qa.json). Brak podejrzanych par zamknięć, 0 ścian terenu powyżej 0,15 m.
- Cztery moduły pytest 77 passed. Dla 12 kamer maksima 1 856 439 High i 546 479 Low (route_s0147). 0 przekroczeń porównawczego progu High 2 mln z test_budget_0221 dla regionu C. Limit Low dla tego pola UNVERIFIED. Pełnego tests/gis nie wykonano z powodu braku zatwierdzonej prywatnej kopii światów bazowych.
- route_obstacles.json wykazuje 0 kolizji i 0 przeszkód wizualnych. Jedyna próbka bez nawierzchni [783712.979,595198.847] wypada poza S po przesunięciu na pas (verify.log). Wymaga kontroli na połączonych światach.
- Obejrzano cztery mapy PNG i cztery porównania ORTO–GLB w junctions/. Przebieg głównych osi odpowiada orto, na rozwidleniu Marka uproszczone gruntowe odgałęzienia po wschodniej stronie, na zachodzie schematyczne miejsca postojowe zamiast rzeczywistej organizacji placu. Czarne części kadrów N/S są poza polem.

## Dostęp i szwy

PBF 2026-11-08, GUGiK i odczyt OSM API 0.6 way/full z 12.12.2026 (live.txt, gates.txt, verify.log, metrics.txt). Obszar 764576064 obejmuje dojazdy z kostki. Na 1306805778, 986449114 i 986449116 są odpowiednio bramy 12102323497, 12102323479 i 12102323461. Na 986449117 brak tagu bramy w sprawdzonych węzłach. Obrys przemysłowy obejmuje także fragment ulicy. Dla 686846915 zero odcinków grafu wewnątrz powyżej 0,1 m, pobliska odnoga 986449127 ma 3 m szerokości w grafie i piasek. Brak potwierdzenia zgody, prześwitu i promienia skrętu ciężarówki dla obu placów (UNVERIFIED). Bez zlecenia i zmian ręcznych.

14 przecięć w metrics.txt. S 81710303 [783711.11,595199] szerokość 6 m, N 305071598 [784266.67,597247] 5,5 m, obie osie dwukierunkowe. E 41529017 oraz 674246605, W pięć przecięć. Brak grafów i światów wszystkich trzech sąsiadów (neighbours.txt). seams.py dla N zatrzymuje się na brakującym grafie, dla W i S zwraca puste tabele. Wszystkie pary UNVERIFIED.

Lider po przejęciu plików uruchamia dla dw676-suprasl-03, bialystok-pieczurki-grabowka i bialystok-bagnowka po uzupełnieniu grafów

~~~powershell
& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/worldgen/qa/seams.py --tiles "$rid,$neighbour" --json "$a/seam-$neighbour.json" --md "$a/seam-$neighbour.md"
~~~

Sprawdzić pasy, Z, pobocza i zapory w obu kierunkach. Lider integruje menu, katalog, build_regions, route_links i tile_graph. Import Win64, PHONE_RUN, przejazd oraz High clear/overcast przed i po u sąsiadów i po na nowym polu oczekują. Brak sceny bazowej nowego pola.
