# ADR 0490 — Zambrów, pole 105 podlaskie-071-088

Status częściowy. GIS wygenerowany, odbiór Win64 oczekuje. Baza 56d07bfd7, produkty c6a086ffe. Zgodnie z ADR 0166 i 0203 przyjmujemy EPSG:2180 [717579,570623,719627,572671], indeks (-29,-12), kotwicę [718603,571647,132.52] i wysokości PL-EVRF2007-NH. Trasa kontrolna DK63 S → N prowadzi do karty 104. Na DK66 używamy osobnych północnych węzłów zgodnie z kierunkiem jezdni.

## Dane i decyzje

Indeks prep3 z przypiętymi adresami WFS GUGiK. Cztery NMT 2025 i cztery ORTO 2024 z manifestów pobrane bezpośrednio z GUGiK, bez ponownego zapytania WFS. BDOT10k GPKG 2014 (kod powiatu), LoD1 2024 i LoD2 2017, Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. 12/12 SHA-256 zgodnych. Po odpięciu junctionów prywatne osm, gugik, derived oraz lokalne generated. Ingest kod 1 skierował na zaakceptowany indeks offline. build_region --offline-index kod 0 w 59,51 s. NMT 117,04–139,78 m, 0 braków, R16 2049² 8 396 802 B. Orto 8192² 16 939 845 B.

Plan 32 256,2 m, graf 30 903,747 m (−1352,453 m, przyczyna UNVERIFIED), 269 węzłów i 315 krawędzi. Plan 1012 budynków WORKING_VALUE, wynik 1030 BDOT + 118 OSM. Oględziny ortho.png pokazują pas bloków przy DK63 i hale na północy, pola między drogami i luźną zabudowę przy DK66. Generator sklasyfikował 40 bloków, 394 domy, 94 hale, 211 biurowych, 407 gospodarczych i 2 zadaszenia. Brak ręcznego przypisania barw 06/11 i pełnej kontroli każdej fasady. Zgodność z typologią elewacji pozostaje do odbioru. 

Magazyn BDOT 326d85c2-357c-11ef-a43b-480fcf3c9bd7 ma 1505 m². Plac odczytany z yard.png w overrides.yaml dał na ścianie docks8 dwie rampy zamiast zera. Materiał i rampy WORKING_VALUE. Brak potwierdzenia manewru, uprawnień wjazdu oraz rejestracji firmy w systemie zleceń. Lider może wykorzystać magazyn po weryfikacji dojazdu.

## Odtworzenie i ryzyko

Standardowy build_world --context --refresh-restrictions przerwał GEOS w paved.py:224 (659,65 s). Siatka 1 mm też zawiodła (484,94 s). Do odtworzenia po stagingu i build_region uruchomić pod slotem heavy przez wgpy.cmd skrypt artifacts/tile-podlaskie-071-088-s25/repair.py z dowodów, następnie scripts/export-route.py --region podlaskie-071-088. Skrypt wywołuje build_world z obiema flagami. Tylko przy wyjątku w _trim_spikes czyści części buforem zerowym i przycina je osobno, z opcją uproszczenia 1 mm WORKING_VALUE. GEOS uznawał geometrię 7772be00-357c-11ef-a772-480fcf3c9bd7:0 za poprawną. Powierzchnia przed i po czyszczeniu 12367,810 m², po przycięciu 12364,343 m². Lider powinien włączyć regresję failed.wkb do wspólnego generatora. Bez tej poprawki standardowa regeneracja jest zagrożona.

## Odbiór

Budowa 978,85 s, eksport 3,76 s. 64 chunki High 656 679 512 B i 64 Low 295 161 232 B. W 19 estymacjach maksima 1 563 546 i 578 525 trójkątów. Wygenerowano 20 unikalnych ID kamer. Cztery zestawy pytest 75 zaliczonych, 2 pominięte w 67,31 s. Testy wykonano na standardowym kodzie, przed dodaniem placu. Trasa 1026 punktów, eksport 2051 m, pomiar route_obstacles 2049,9 m. Przy półszerokości 1,2 m i wysokości 0,35–3,8 m po 0 koliderów, przeszkód wizualnych i próbek bez nawierzchni. Poza trasą 18 lane_blind_end i 1 arrow_no_exit.

DK63 2049,560 m, 25 dwukierunkowych krawędzi. S [717830.685,570623] ↔ N [717787.797,572671]. DK66 2328,764 m, 26 jednokierunkowych i 13 dwukierunkowych. N [718304.700,572671] → E [719627,571404.325] → N [718312.892,572671]. Cztery check-route OK, po 26 i 27 węzłów. Na 30 drogach OSM obu DK 10 t/oś, 29 z limitem 50 km/h, brak maxspeed na 755869341. Brak tagów budowy i zakazu hgv na tych drogach. Stan bieżący, DMC, skrajnia i legalność zestawu UNVERIFIED. KRTG 315/315, 35 jednokierunkowych, 69 z limitami. Trzy relacje only_right_turn 11131707–09, dwie zmapowane, jedna wymaga sprawdzenia przy integracji.

Końce grafu W 7, E 3, S 3, N 18. Brak produktów sąsiadów 070-088, 072-088, 071-087, 071-089 w tej gałęzi. Nie potwierdzono szwów parami ani dezaktywacji zapór. Obejrzano mapy GIS i trzy porównania skrzyżowań. Na DK63 przy wlocie i parkingu widać różnicę w obrysie utwardzenia i wyspy, na DK66 uproszczone pobocza. Do kontroli z kabiny również przystanki i wjazdy. Bez uzgodnienia Win64 nie wykonano importu, High clear/overcast ani pomiarów przejazdu, VRAM i tekstur. Brak bazy przed. Po integracji karty 104 lider powinien porównać szew i wykonać oba przejazdy po kontroli PHONE_RUN.
