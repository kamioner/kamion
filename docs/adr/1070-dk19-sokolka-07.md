# ADR 1070 — DK19 Wasilków – Sokółka, odcinek 7

20.12.2026 · WIP · d67-etap9 · odbiór Win64 oczekuje

## Decyzja

Zachować oś OSM 569433549, start, via i koniec z planu oraz sources.authored.json.
Prywatne raw/derived, osm i gugik. SHA-256 zgodne dla 12/12 plików.
Ingest kończy przez SystemExit po rozpoznaniu zatwierdzonego indeksu.
Pole rebuild generowane w region.yaml pomija tryb offline. W tej fali
użyć wrappera lidera i poniższych komend, dla build_world zająć slot heavy
i zwolnić go w finally.

~~~powershell
$rid = 'dk19-sokolka-07'
wgpy.cmd tools/worldgen/build_region.py --region $rid --offline-index
wgpy.cmd tools/worldgen/roads/build_world.py --region $rid --check-route
wgpy.cmd tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
wgpy.cmd scripts/export-route.py --region $rid
~~~

## Wynik i szwy

Przed budową definicja bez grafu, wysokości i kamer. Po budowie 23 węzły,
16 krawędzi, 62 budynki, 516 punktów eksportu i 8 kamer, w tym route_s0172,
route_s0516 i route_s0859. Kotwica (784139, 610559) ma wysokość 149,89 m
PL-EVRF2007-NH. NMT 137,14–179,48 m, 0 braków w 2049 × 2049 próbkach,
ortofoto 2024 bez brakujących pikseli. Wspólne arkusze z 06 (A-b-4-2
i B-a-3-1) i 08 (B-a-1-3 i B-a-3-1) mają zgodny rocznik 2025 i prefiksy SHA.
Porównanie gotowych R16 sąsiadów oczekuje.

| Szew | Punkt grafu EPSG:2180 | Odchyłka od przejazd.csv tam i z powrotem |
|---|---|---|
| 06/07 | 784623.662, 609535.000 | 0,270 mm |
| 07/08 | 785163.000, 610413.925 | 0,381 mm |

Sprawdzono graf 07 względem obu kierunków planu. DK19 jest pojedynczą
dwukierunkową krawędzią 1031,211 m między brzegami. KRTG ma 7 składowych.
Jedyny lane_blind_end leży poza trasą przy n9508775683. Brak ścian terenu > 0,15 m.

Narożniki bbox mieszczą się w obwiedni PBF podlaskie-261108.
Way 569433549 ma highway=trunk, dwa pasy, maxaxleload=11.5 i maxspeed:hgv=70.
Brak tagów hgv, maxweight, bridge, construction i oneway na tej osi.
Odświeżono ograniczenia skrętów, 0 relacji. Stan robót, oznakowanie i nośność
w terenie UNVERIFIED. Dane © OpenStreetMap contributors, ODbL 1.0, oraz GUGiK.

## Odstępstwo i odbiór

Pierwsza budowa przerwana w roofs._domains przez GEOS TopologyException.
W overrides.yaml wpis dk19-07-f964-roof upraszcza jeden dach do hip
(WORKING_VALUE, UNVERIFIED). Ponowna budowa zakończona. Po naprawie
generatora zweryfikować połacie z ortofoto i ponowić próbę bez obejścia.

Cztery wskazane zestawy pytest dały 75 zaliczonych, 2 pominięte.
Generator zastąpił szablon definition_only. Brak bazy przed. Lider po
uzgodnieniu importu i zajęciu slotu uruchamia pwsh scripts/import-region.ps1
-Region dk19-sokolka-07, sprawdza PNG High clear i overcast i przejazd
06–07–08 w obu kierunkach. Odtworzyć KRTG przy integracji, plik bytes
odłożono do dowodów.
