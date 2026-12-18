# Karta 505 • tile-podlaskie-088-151-s25

Wstrzymana przed ingestem. Baza 470d98e177df6ccae8f82a04f9cc84f267f18189, HEAD 98caa36f334a1bdc1c7f549a9badedfbd8f672ff. Rejestr 182c8836bd obecny. Zmiany w STATUS.md, docs/adr/0891-podlaskie-088-151.md i Data/Regions/podlaskie-088-151/{junction_checks,control_cameras_place}.authored.json. Przed 0, po 8 kamer i 8 kontroli. Bez zmiany sources.authored.json.

18.12.2026 od 03:52:30 do 03:58:52 czasu lokalnego (od logu CheckOnly). CheckOnly exit 1, DetachDerived exit 1 najpierw przez alias C, potem na E brak cache (check.log, stage.log, stage-real.log). Brak 4 ASC, 4 TIF i 2 GPKG ZIP w ścieżkach manifestów, rozmiary oczekiwane w files.txt. SHA tych wejść i LOD UNVERIFIED. Derived nadal wspólny, generated nie istnieje. Pokrycie planowane 4464769 próbek i 67108864 pikseli, brak pomiaru. Pin 2025 zgodny z E/S/N, W bez potwierdzenia. Wysokości styków UNVERIFIED.

OSM 77939164 B SHA256 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. Zakres authored mieści się w nagłówku PBF. © OpenStreetMap contributors ODbL. osm.py, nodes.py i qa.py uruchamiane przez wgpy.cmd. roads.json i osm.log zawierają 29 przecięć EPSG:2180 dla bbox 752395 699647 754443 701695, także track. Odległość do geometrii tego samego way u sąsiada do 0,0005 m dla dopasowanych punktów. W brak grafu, track E/S/N bez dopasowania. To kontrola jednostronna.

- S61 plan 4245,7 m, pomiar 4245,704 m. S x 752924,72 → N x 753467,20. N x 753454,59 → S x 752911,49. Dwa pasy na jezdnię. Tagi maxaxleload 11.5, maxspeed:hgv 80, toll:hgv yes, maxheight default bez pomiaru skrajni.
- DW652 plan 2628,7 m, pomiar 2628,684 m. N x 752577,39 ↔ E y 700303,82. S x 753019,27 secondary bez ref. Węzły lokalne m.in. 1714832305 i 5041575129 na 223282736 (nodes.log). Brak włączenia S61. Brak highway construction/proposed i hgv=no w badanym zbiorze. Graf kierunkowy po XY bez egzekwowania relacji z ADR 0891, legalność przejazdu UNVERIFIED.
- 14,953 km bez track wobec 15,5911 km planu, inny filtr. 70 ways building przecinających pole wobec 68 planowanych, bez deduplikacji obiektów. Bramy 13879140361 i 13879186568 bez szerokości. Nie potwierdzono dojazdów do posesji, przystanków ani dominant.

tests.log exit 0, 77 PASS / 137,40 s (budget_0221, typology_0238, world_v31, hero_bridge). Bez build_region, route_endpoints, check-route, build_world, eksportu, pomiaru kolizji, rastrów, chunków, importu, PNG High clear/overcast i telemetrii. Odbiór playera oczekuje. Brak podstaw do decyzji o kaflu kontekstowym.

Lider powinien przywrócić cache prep5, następnie wykonać

    Set-Location E:\kamion-wt\tile-podlaskie-088-151-s25; pwsh scripts/stage-podlasie.ps1 -Region podlaskie-088-151 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

Po exit 0 powtórzyć z -DetachDerived zamiast -CheckOnly, sprawdzić izolację i wznowić build_region --offline-index. Import po uzgodnieniu.

## Rozmiary dowodów i SHA256
- check.log 509 B BDB260C8A85DAE94B48990245750302788BBE2CD50CAA901288685CB1C4BD9A7
- files.txt 792 B 571F10BE947BBA0883533E97400F20C6F03CE8B0FE462C06C519B0CB9C48A51E
- nodes.log 2632 B 5D3D1A3A9DCAD73792DD9D64B9E66F5E7ADD648F78596F692EBE3D202EBC8060
- nodes.py 601 B 6B19000D5766E45CB15C3A7F8E6BDC01088463F30863134BB8C2F659D09CC6C4
- osm.log 5536 B 72BAC511137E2AD0078ACFF4C85850ED62408DC4AA5DABE354B3D4E97F759055
- osm.py 3114 B 3B6E7067B805246F519192F824D9C8A20D0DCCFA44485F13B4B3D18E74F4D0EB
- qa.py 1610 B 880BE7C8F4EC24947AB85BE46FF500D4C1F49A4DAD35AE1116C24300B71F53DE
- roads.json 21036 B 18ECAC37ECCEE2A8D337AB2A0BF515B71941712DEF9CF16F986107707217524D
- stage-real.log 465 B 03F7CDEF5F55C4009B132FD6569C02BCA24DDF348A6FCC574C2A2560425487E7
- stage.log 343 B 5CC6FD818DEDFA3B89E72DC44D47801C08891498080C65190DB8408D409C0001
- tests.log 194 B BFA847F2DC304DC4E1F58D7F7CAC89DFE8E36425F6912A00E3E9770C0DF5FCF6
