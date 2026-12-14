# Podlaskie 099-072 · karta 52 · ADR 0437

**Gotowy świat offline. S19 zamknięta według przypiętego OSM. Odbiór szwów i playera oczekuje.** Brak wcześniejszej bazy świata tego ID. Zmiany od 4a4f4f583 w files.txt, dodatkowo niniejszy raport. Pełne SHA-256 i bajty produktów w sha256.txt. Prywatne GLB, rastry i KRTG pozostają w worktree, bez integracji katalogu gry.

## Źródła i geometria

stage-podlasie z DetachDerived zweryfikował rozmiary i SHA 12/12 plików z cache lidera. Indeks offline GUGiK, bez ponownego pobrania WFS. N-34-131-A-a-2-1 do 2-4 dla obu produktów. BDOT10k i LoD 2003. Pin NMT 2025 z sources.authored.json. EPSG:2180 [774923,537855,776971,539903], początek [775947,538879,156.61] PL-EVRF2007-NH. NMT 2049², 137,11–164,09 m, brak luk. Orto 2024 8192² po 0,25 m, brak pustych pikseli. SHA rastra dec8ab89336631d2674f73a5af37be1a533d9dae3d88718433925a0311b242a3. Dane GUGiK, © OpenStreetMap contributors ODbL. Manifesty wejść i licencje w region.yaml.

Plan dróg 10,3459 km, pomiar 10,345866 km. Graf 35 węzłów i 30 krawędzi, KRTG 30/30, 0 relacji zakazów skrętów. S19 z planu 2894,8 m, pomiar 2894,802 m. N→W 1425,343 m i W→N 1469,459 m, wszystkie krawędzie access=no, bez wyjątku HGV. Brak motorway_link. Serwisowe 2725,552 m, 4/13 krawędzi zamknięte, w tym przewiązka 1559823847. Zdjęcia pokazują roboty, różnicę między objazdem w 2024 i docelowym wiaduktem OSM 261108. Nie ustalono bieżącego otwarcia. Dowody audit.log, verify.log, qa0–3.png, junctions/*.jpg i preview.png. Obejrzano wycinki północny, wiaduktu i zagród oraz zestawienie czterech widoków GLB z orto. Czarne marginesy na szwach są poza polem.

Boćki 0024035 bez zabudowy w polu. Dubno 0024147 ma 8 centroidów OSM i 12 BDOT zgodnie z planem. Przecięcia dają odpowiednio 9 i 13. Generator zachował 13 obrysów BDOT (2 domy i 11 gospodarczych), w tym 85B5 ze środkiem N 537853,615 poza polem. Przy odbiorze S sprawdzić podwójne wystąpienie. Główne dachy zagrody przy lesie pokrywają się z obrysami, drobne zadaszenia i dojazd od drogi pozostają UNVERIFIED. Typologia research/podlasie/wies — rozproszone zagrody, otwarte pola i przerwy między siedliskami. Brak przesłanek dla pierzei miasteczka. Brak punktów z wyciągu OSM, świątyń w funkcjach budynków i trafień OT_OIKM_P, OT_KUKO_A/P. Nie potwierdzono przystanku, kościoła ani cerkwi.

## Kontrola i wyjątki

Trasa lokalna W–S przez wiadukt, 2031,363 m po osi w obu kierunkach, 5 węzłów, 1016 punktów eksportu. Brak zakazów HGV w odczytanych tagach tej trasy. Nośność, znaki i przejazd zestawu UNVERIFIED. edge_closures 0 par, route_obstacles 0 kolizji i 0 przeszkód wizualnych. Wszystkie 3 próbki bez nawierzchni wypadają poza zakresem ±1024 m (W 0,870 m, S 0,196 i 1,267 m). Nie zatwierdzać samodzielnego startu. Poza trasą przy W dwa P-7b poza jezdnią 1029987184 i obstacle_in_lane na 1430866083. Cztery ściany terenu powyżej 0,15 m, maks. 0,554 m. Szczegóły generated/*_qa.json, measure.log, route_obstacles.json i gis.log.

Brak przyległych region.yaml i grafów do porównania w tej rewizji. Wszystkie szwy jednostronne UNVERIFIED, XYZ w audit.log. N 099-073 ma 4 końce, w tym S19 E 775277,190 / 775291,484 i Z 153,73 / 153,75 m. W 098-072 ma 7 końców, w tym S19 N 538528,708 / 538487,150. S 099-071 i E 100-072 po 2 końce.

## Czas i budżet

14.12.2026 lokalnie. Ingest 19:08:21–19:08:22, build_region 19:08:34–19:10:23 według czasów logów. build_world z kontekstem i odświeżeniem ograniczeń 757,81 s, eksport 8,35 s. Wszystkie wyjścia w times.log mają kod 0. Slot heavy zwolniony. Cztery wskazane zestawy pytest 75 zaliczonych, 2 pominięte w 126,72 s (tests.log). Prywatne derived regionu 484763026 B, Data/Regions 717432 B.

| Tier | Chunki | GLB w bajtach | Maks. trójkątów w estymacji | Przekroczenia limitu trójkątów |
|---|---:|---:|---:|---:|
| High |64|338098984|1201482|0 przy 4 mln|
| Low |64|61478924|331485|0 przy 1,5 mln|

Lider powinien rozstrzygnąć kafel kontekstowy dla S19, po integracji 099-073 i pozostałych sąsiadów wykonać seams.py oraz sprawdzić końce trasy i obrys południowy. Brak uzgodnienia importu Win64. Po uzgodnieniu sprawdzić PHONE_RUN, wykonać High clear i overcast, przejazd oraz pomiar VRAM i tekstur (5 GB i 256 MB WORKING_VALUE). Brak pomiaru FPS i draw calls. Render GIS nie zalicza odbioru w playerze.
Rewizja produktów przed raportem 6b025f2778aa0a02a508ad62487ff6c54ff055ff.
