# ADR 0613 — Kowale, podlaskie-114-121

Status częściowy. Odbiór zablokowany. Karta 227, plan 112, siatka ADR 0203 (14, 21), eksport jak w ADR 0166.

## Decyzja

Trasa kontrolna DK19 z południa od 114-120 na wschód do 115-121. Oddzielna jezdnia powrotna. EPSG:2180, S→E (806441.274, 638207) → (807691, 639393.049), 1810.118 m osi. E→S (807691, 639407.135) → (806425.290, 638207), 1833.376 m. OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL, ways 1428699206/7 i 1271826148–151. Dwa pasy na jezdnię, oneway, 100 km/h wg OSM, dwa obiekty bridge. Brak zakazów hgv i relacji restriction na tych odcinkach w wycinku. DMC, skrajnia i legalność konkretnego zestawu UNVERIFIED. 4,5 m w grafie to wartość domyślna.

Orto GUGiK 2024 pokazuje roboty w korytarzu. [GDDKiA z 27.07.2026](https://www.gov.pl/web/gddkia-bialystok/od-granicy-do-wezla-sokolka-polnoc-po-dwoch-jezdniach) potwierdza ruch po dwóch jezdniach. Zachowujemy nowsze osie OSM. Niweleta na NMT 2025 i zgodność końcowych pasów wymagają kontroli w playerze. Kotwica (806667, 639231, 142.42) PL-EVRF2007-NH.

## Zabudowa i granice

Na orto wieś leży na północny zachód od głównej trasy. Wzdłuż w238964650 domy przy drodze, wydłużone podwórza i zabudowa gospodarcza z tyłu, przerwy między grupami. W pasie do 80 m od osi przy rzutowaniu centroidu wewnątrz odcinka 455,52 m mediana odległości obrysu od osi wynosi 7,38 m dla 21 domów i 36,78 m dla 46 gospodarczych. Dwa połączenia service dzieli 259,4 m. Na orto widać więcej wjazdów, więc ten odstęp nie opisuje rytmu zagród. Bez podmiany typologii i dopisywania przystanków. Dowody fronty.png i local.log. BDOT10k 2011 oznacza powiat. 243 centroidy, 247 obrysów, dodatkowo 104 OSM.

Graf 19017,839 m. Południe 11/11 zgodnych par współrzędna i way z grafem a8ce2d651. W 2, E 7, N 8 przecięć do kontroli z sąsiadami. Nie potwierdzono przejazdu w streamingu.

## Wynik odbioru — zablokowany

Karta 227 pozostaje poza wydaniem. Produkty diagnostyczne 6de7dec01 w artifacts/produkty-podlasie/podlaskie-114-121. Trzy niezależne problemy wymagają decyzji lidera.

1. build_world --context --refresh-restrictions zakończył się kodem 1 po 941,48 s. Pierścień far_field wychodzi poza pokrycie PRG/BDOT o 18 196 406 m² (world.log). Brak far field i jego manifestu. Lider powinien rozstrzygnąć zasięg przy granicy państwa.
2. check-route OK w obie strony (7 i 5 węzłów), ale kontrola GLB wykryła na każdej jezdni 2 grupy koliderów i 3 wizualne pod wiaduktem w1427565379. S→E 1308–1320 m, E→S 490–502 m. Kolizje z krawężnikiem i stalą. Sprawdzić roads/profile.py, clearance_requirements uwzględnia dolne drogi z ground_z, a obydwa łańcuchy DK19 zawierają też mosty dalej na wschód. Hipoteza przyczyny UNVERIFIED. Bez źródła dla rzędnych nie wymuszono wysokości. Lider rozstrzyga naprawę profilu lub status kontekstowy.
3. edge_closures_check zgłasza 3 pary. Na E w248353378 / w778116275 odstęp 0,39 m, 50°, przecięcie niecięte przez ResolveClosures, blokada importu. Pozostałe E DK19 0,08 m oraz S service 0 m (cięte). Wymagana kontrola z aktywnym 115-121.

## Pomiary

- Przed pracą tylko sources.authored.json w regionie. Staging 12 plików 578 452 394 B, SHA zgodne. Po niedostępności cache prep4 pobrano 4 ASC i 4 TIFF z przypiętych URL GUGiK. ingest kod 1 zgodnie z accepted offline index, build_region --offline-index kod 0 w 81,45 s. Bbox [805643,638207,807691,640255], orto 8192² i NMT 2049² bez luk. Logi stage2, ingest, region, inputs.txt, SHA256.txt i times.txt.
- Od zera do 64 GLB High 498 423 124 B i 64 Low 222 261 668 B. 16 kadrów bez far field, maksima szacowane 1 498 817 / 498 574 trójkątów. KRTG 134 węzły, 127 krawędzi, 11 jednokierunkowych, 0 relacji zakazów. Spójność poza trasą 3 lane_blind_end, 1 marking_off_carriageway, 3 obstacle_in_lane. Trzy ściany terenu powyżej 0,15 m, maks. 0,5 m.
- Eksport S→E 904 pkt, kontrola 1807,5 m, odwrotnie 919 pkt i 1836,2 m. Po jednej próbce bez nawierzchni. S→E lokalne EN [−224,025, −1024,788] poza rdzeniem, E→S lokalizacja UNVERIFIED. Dowody route_obstacles.json, revcheck.json, closures.log i detail.log.
- Szew z magazynem 114-120 (925e3270c), 11 dróg, 8 przejść, 0 FAIL i 0 UWAGA w seams.md. Maks. ΔZ 2049 próbek R16 0,000794 m po zaokrągleniu w górę. Odległość końców eksportu S→E po uwzględnieniu kotwic 0,375 m. Dowody pack.log i endpoints.txt.
- Testy budget_0221, typology_0238, world_v31 i hero_bridge pod heavy, 75 zaliczonych, 2 pominięte w 136,13 s (budgets.log). Slot zwolniony. Obejrzano PNG GIS w qa.jpg, ortho.jpg, fronty.png i porównania junctions w views.jpg oraz blocked.jpg. Ocena z kabiny, dominanty, przystanki, Win64, High clear i overcast przed/po oraz przejazd przez szew oczekują uzgodnienia Unity i usunięcia blokad. 5 GB VRAM i 256 MB tekstur WORKING_VALUE, brak pomiaru.
- Po naprawach ponowić pod heavy build_world, export-route, obie kontrole przeszkód i zamknięć, następnie uzgodnić import po sprawdzeniu PHONE_RUN.

