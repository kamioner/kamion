# Białystok – Starosielce Zachód, kafel 9

**Zbudowany offline. Odbiór warunkowy.** Dwa błędy szwów poza trasą, kontrola zapór z kodem 1 i brak próby zestawu. Gałąź tile-bialystok-starosielce-zachod-s25, main włączony lokalnie w 248b554e2. Bez publikacji.

## Produkty i odtworzenie

Przed wznowieniem istniał region z grafem, bez świata i eksportu. Po wznowieniu graf zachował 442 węzły, 492 krawędzie i 1876 budynków. Przybyło 64 High (801 649 852 B), 64 Low (394 396 796 B), 14 doków i trasa 804,98 m (403 punkty wobec 807,79 m osi grafu). Osiem węzłów przeszło check-route.

- Data/Regions/bialystok-starosielce-zachod/ zawiera region, graf, budynki, teren, orto, manifest, wejścia autorskie, ograniczenia, trasę i generated. Ponadto sześć manifestów Data/SourceManifests, KRTG i meta w CabDisplay/Nav, ADR 0369, STATUS.md i niniejsze dowody. Pełny wykaz daje git diff --name-only 9eadcb402 HEAD.
- Prywatne Data/raw/derived/bialystok-starosielce-zachod/ w tym worktree jest poza Git. Zachować do przekazania. [SHA-256 i bajty](sha256.txt) dotyczą lokalnych produktów. [Weryfikacja](verified-products.json) obejmuje bbox [770827,591103,772875,593151], orto 8192², NMT 2049² bez luk, 117,62–150,18 m, Z kotwicy 127,61 m.
- Staging 15 plików, 610 239 379 B. Do odtworzenia z katalogu worktree w PowerShell 7, przy prywatnych katalogach i zaakceptowanym indeksie użyć poniższej sekwencji. Przy wznowieniu powtórzono CheckOnly i wykorzystano istniejący build_region. Czasy w build-region-time.txt, build-offline-time.txt i checks.txt. Region 165,60 s, kontrola 2,99 s, świat 3248,62 s, eksport 12,19 s. Sloty zwolnione.

~~~powershell
$rid='bialystok-starosielce-zachod'
$a="artifacts/$rid"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
pwsh -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD -CheckOnly
pwsh -File $a/stage-private.ps1
$env:KAMION_OFFLINE=1
& $wg -B tools/worldgen/wave_inputs.py "$a/wejscia" --tiles $rid --write
& $wg -B tools/worldgen/build_region.py --region $rid --offline-index
pwsh -File $a/build-offline.ps1
pwsh -File $a/checks.ps1
& $wg -B $a/trace.py
& $wg -B $a/metrics.py
& $wg -B $a/contact.py
~~~

## GIS i ograniczenia

[Budżety](budgets.log) 75 passed, 2 skipped. [Dodatkowe GIS](gis.log) 84 passed. Zakres w [checks.txt](checks.txt). Brak zatwierdzonej prywatnej kopii produktów innych regionów do całego tests/gis, które może je nadpisywać. Nie klasyfikowano pominięć jako zaliczonych.

Dwa z 12 oszacowań bez okluzji powyżej 2 mln High i 600 tys. Low z docs/06. route_s0135 osiąga 2 305 633 / 797 855 trójkątów, roundabout_02_above 2 174 743 / 784 140. Zmierzyć obie kamery w playerze. Generator wykazał 10 ścian terenu powyżej 0,15 m (maks. 1,04 m) i 33 przypadki poza trasą (30 ślepych pasów, 2 krawężniki, przeszkoda w1441743236). Szczegóły w generated i build-world.log.

[Obwiednia](route_obstacles.json) ±1,2 m, Z 0,35–3,80 m. Zero kolizji i przeszkód wizualnych. [Ślad](trace.log) wskazuje jedyną próbkę bez powierzchni na końcu EN lokalnym [662.388,1024.614], 0,614 m poza polem. Powtórzyć na połączonych kaflach.

| Para | Drogi | FAIL | UWAGA | PRZEJŚCIE | Do rozwiązania |
|---|---:|---:|---:|---:|---|
| [DW669](seam-dw669-starosielce.md) | 18 | 1 | 0 | 1 | w37732639 Z 144,71 / 144,59 m. Surowe NMT p95 0,1596 m, maks. 0,6301 m. Uzgodnić arkusze i wysokość na granicy. |
| [Porosły](seam-bialystok-porosly.md) | 19 | 1 | 3 | 6 | w248109972 odcięta filtrem sąsiada (ADR 0292), uwagi także w208193918. NMT maks. 0,0005 m. |
| Klepacze | — | — | — | — | Brak roads.graph.json w scalonej bazie. Powtórzyć po integracji. |

Obie pary mają po jednej drodze trasy bez FAIL. Kod procesu seams 0 nie oznacza zgodności. [Kontrola zapór](edges.log) jak przed budową, dwie pary 208193918/221526900 i 217593799/37745823 oznaczone cut by ResolveClosures. Potwierdzić po imporcie. Zachód poza planem.

## Oględziny i dojazd

Obejrzano [11 par orto–GLB](junctions.jpg), [cztery mapy](map.jpg) i [graf na orto GUGiK 2024](ortho-graf-kandydaci.png). Pełne obrazy w junctions i map. Układ wysp i wlotów Popiełuszki odpowiada osiom na zdjęciu. Na Technicznej widać dojazd od Elewatorskiej. Główna kandydatura dla fikcyjnego zlecenia to 215126997, gdzie widać ciężarówki i utwardzony plac. Geometria placu w GLB jest uproszczona. OSM 261108 a zapis aktualny z audytu (osm-current*.json i osm-pinned-audit.json) różnią się na tym obrysie v11/v13 o 41,197 m Hausdorffa. Nie wyznaczać rampy z centroidu. Dla 196784131 droga 196784107 jest gruntowa. Przy 339398420 orto pokazuje wjazd od Elewatorskiej bez ciągłej osi do hali w grafie.

Elewatorska 793201202 v5/v6 różni się o 0,003 m. Kierunkowe 188199670 i 215126866 prowadzą w stronę północną. W zapisanych tagach pięciu osi brak potwierdzenia tonażu, wysokości i prawa wjazdu na place. Najciaśniejszy skręt w próbce 119 [772649.144,592603.519] ma promień trójpunktowy 4,64 / 5,77 / 7,09 m przy odstępach 2 / 3 / 4 próbek ([pomiar](metrics.txt)). To krzywizna linii prowadzenia. Promień manewru przy bramie, prześwit, legalność i przejezdność zestawu pozostają UNVERIFIED.

## Lider

Zabezpieczyć derived przed usunięciem worktree. Uzgodnić oba błędy z sąsiadami według ADR 0369 i ponowić checks.ps1 z Klepaczami. Po odbiorze dopiąć region_catalog, region_menu, build_regions, route_links i tile_graph dla E/N/S. Wspólne pliki bez zmian. Brak bazowej sceny nowego kafla. Import Win64, PHONE_RUN, VQA High clear/overcast z sąsiadami i przejazdy w dozwolonych kierunkach oczekują na lidera. Dowody zapisano w worktree, bez kopiowania do głównego checkoutu.
