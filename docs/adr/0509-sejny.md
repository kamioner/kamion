# ADR 0509 — Sejny, podlaskie-103-152

## Decyzja

Karta 124, plan 529, siatka ADR 0203 (3,52). Stosujemy regionalne punkty trasy ADR 0166. Wlot roboczy od 104-152 na DW653, dalej przez rondo z DW663 i centrum do granicy 102-152. Akceptacja wlotu przez lidera oczekuje. Nie otwierać krawędzi wyłącznie na podstawie grafu.

EPSG:2180 [783115,701695,785163,703743], kotwica [784139,702719,134.66]. PL-EVRF2007-NH, NMT 2024, orto 2024, BDOT10k 2009 (TERYT powiatu), LoD1 2024 i LoD2 2017 z GUGiK. Geofabrik podlaskie-261108 © OpenStreetMap contributors, ODbL. Manifesty offline prep3, pin w sources.authored.json. Po prywatnym stagingu uruchomić przez wgpy.cmd tools/worldgen/build_region.py --region podlaskie-103-152 --offline-index.

## Pomiary i ryzyko

38 828,13 m grafu wobec 39 178,8 m planu. Różnica 350,67 m, przyczyna UNVERIFIED. DW651 246,471 m, DW653 2934,688 m, DW663 413,587 m. 1582 obrysy BDOT10k i 296 OSM, w tym 291 domyślnych wysokości. Plan 1637 OSM WORKING_VALUE ma inny zakres. Typologia Sejn 006/018/048 to odniesienie dla Piłsudskiego. Bez przypisania wzorca do niepotwierdzonych obiektów.

W 5 przecięć, bez błędów z 102-152. S 6, DW663 różnica 0,02 m. Odbiór S blokuje w794910760 [784706.685,701695], Z 137,54 m wobec 137,23 m z NMT 2018 w 103-151. Wymaga wspólnej decyzji o niwelecie. E 5 i N 2 bez produktów, UNVERIFIED. Raport i dowody w artifacts/tile-podlaskie-103-152-s25.

## Weryfikacja kierunku

Pierwszy eksport W–E (2363 m) przecina kolider krawężnika na w693807772, s 576–588 m. Po odwróceniu punktów i ponownym build_world --context --refresh-restrictions oraz export-route.py wybrano E–W (2352 m). Skan GLB bez kolizji, przeszkód wizualnych i braków nawierzchni. W–E pozostaje zablokowany do naprawy. Sprawdzić 7 lane_blind_end na trasie, parę zamknięć przy W i 2 z 23 kadrów powyżej porównawczego progu High 2 mln. Odbiór Win64 oczekuje.
