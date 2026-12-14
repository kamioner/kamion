# Podlaskie 069-087 • ADR 0410 • 14.12.2026

**Wynik częściowy — GIS i świat gotowe, integracja szwów i player oczekują.** Nowe pole bez wcześniejszego świata. Rewizje f273f1aa9, 481cd4bdc, 877373d0a, 242ada76a. Zmiany w Data/Regions/podlaskie-069-087 (region, teren, orto, manifest, graf, budynki, trasa, restrykcje, kamery i kontrole), ADR 0410, STATUS.md i niniejszy raport. Rejestr i piny lidera bez zmian.

## Przebieg i dowody lokalne

W worktree katalog artifacts/tile-podlaskie-069-087-s25/private zawiera izolowane Data, produkty GLB w Data/raw/derived/podlaskie-069-087/world oraz QA w Data/Regions/podlaskie-069-087/generated. Nie kopiować całego private do repo. Dowody obok private. sha.csv zawiera rozmiary i SHA-256 źródeł i produktów. PBF 261108 SHA-256 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. Źródła © OpenStreetMap contributors ODbL, Geofabrik, GUGiK wg manifestów.

Staging stage-podlasie.ps1 -DetachDerived, 11/11 plików po SHA (stage.log). Cztery NMT 2025, trzy orto RGB 2024 i powiat 2014. Wykorzystano indeksy offline lidera bez ponownego WFS i ingestu sieciowego. Przez wgpy.cmd w private kolejno build_region.py --offline-index, roads/build_world.py --check-route dla WN i NW, --context --refresh-restrictions, scripts/export-route.py i QA z --region podlaskie-069-087. Slot heavy zwolniony w finally. Pierwsze błędy zależności kopii (Overrides, lod_policy, junction_checks i route_links) uzupełnione. Wyniki końcowe w region2.log, NW.log, WN.log, world.log, qa.log (pierwsze próby QA), render.log, obstacles.json, reverse.json, gaps.log, reverse-gaps.log i tests.log.

- Bbox 713483 568575 715531 570623, kotwica 714507 569599 131,05 m EVRF. NMT 123,52–140,56 m, 2049² R16 8 396 802 B, orto 8192² 15 217 003 B. Braki 0 i 0.
- Świat od zera do 64 High (460 825 708 B) i 64 Low (179 927 836 B). Czas polecenia 673,55 s, wewnętrzny zegar świata 520,4 s. Maksima estymacji klatki 892 696 / 289 360 trójkątów poniżej progów docs/06. Cztery wskazane zestawy pytest 75 passed, 2 skipped w 99,77 s. Bez pomiaru VRAM.
- Plan 9,1739 km i 1960,0 m S8, pomiar 9173,919 m i 1959,965 m. 35 węzłów, 30 krawędzi, 1528,323 m service, brak motorway_link. OSM (osm.log) obie jezdnie po dwa pasy, oneway=yes, bez construction i zakazu HGV, maxspeed:hgv 80, toll:hgv yes, maxaxleload 11,5. Limit ogólny grafu 120, skrajnia 5 m domyślna UNVERIFIED. Way 1290075464 access=no emergency=yes. Brak relacji zakazów skrętu. To ocena danych do gry.
- N→W 517966992 dwa węzły, 479 punktów, 957,4 m. W→N 508942883 trzy węzły, 502 punkty, 1002,5 m. Obie trasy zero trafień wizualnych i kolizyjnych. Brak powierzchni odpowiednio 3 i 0 próbek, wszystkie trzy poza bbox o 1,455 i 0,081 m na N oraz 1,344 m na W. Przywrócono eksport N→W. edge_closures 0 par podejrzanych, ściany terenu >0,15 m zero. Poza domyślną trasą road_consistency_qa.json zgłasza 3 obstacle_in_lane, 1 lane_blind_end i 1 marking_off_carriageway.
- seams.csv zawiera 18 punktów granicznych z Z. N 069-088 pięć, S8 E 714180,548 i 714215,112 przy N 570623. W 068-087 pięć, S8 N 569967,145 i 569938,166 przy E 713483. S 069-086 cztery, E 070-087 cztery. Brak sąsiednich terrain.json w worktree, także dla starszych regionów. Zgodność dwustronna UNVERIFIED.

## Wsie i kontrola obrazu

BDOT BUBD 178 centroidów jak w planie, 184 przecięcia, zachowano 184/184 ID, dodatkowo 27 obrysów OSM = 211. bdot.log, private/audit.py. Podział wg karty WORKING_VALUE, bez niezależnej granicy SIMC i bez sumowania obszarów nadrzędnych.

| Wieś | SIMC | Centroidy wg karty |
|---|---|---:|
| Krajewo-Korytki | 0411000 | 125 |
| Krajewo-Łętowo | 0411016 | 2 |
| Stare Wądołki | 0411230 | 35 |
| Wądołki-Borowe | 0411329 | 16 |

BDOT 102 gospodarcze, 74 jednorodzinne, 4 warsztaty i 4 inne. Generator 74 house, 104 shed, 4 hall, 28 office i 1 block. Klasy office i block do sprawdzenia na tle rozproszonej zabudowy zagrodowej z research/podlasie/wies. Brak miasteczka w karcie. Nie potwierdzono każdego dachu względem orto ani przypisania dodatków OSM do wsi.

Obejrzano QA.png i stops.png z pięciu zestawień junctions/*.jpg. Osie podwójnej S8, dróg równoległych i rozwidlenie we wsi odpowiadają układowi orto. Rzut kontrolny nie pokazuje pełnych brył zabudowy. BDOT OIKM_P wskazuje przystanki (713587,32 569813,28), (713601,95 569743,62), (714218,98 569923,05). Na orto przy parze widoczne przejścia, niewidoczne na rzucie GLB. Brak trafień OSM w badanych węzłach transportu i kultu oraz kościoła lub cerkwi w funkcjach BUBD. Orto nie rozstrzyga funkcji budynków.

## Lider

Dostarczyć prywatne produkty sąsiadów, najpierw 069-088 i 068-087. Uruchomić przez wgpy.cmd tools/worldgen/qa/seams.py --tiles podlaskie-069-087,podlaskie-069-088 --json ../N.json --md ../N.md i powtórzyć dla W/S/E. Sprawdzić trzy próbki za szwem, pięć ostrzeżeń lokalnych i przystanki. Bez uzgodnienia nie wykonano importu Win64, visual-qa High clear/overcast ani przejazdu i pomiarów 5 GB VRAM / 256 MB tekstur WORKING_VALUE. Po uzgodnieniu sprawdzić PHONE_RUN, slot i przejechać oba kierunki w playerze.
