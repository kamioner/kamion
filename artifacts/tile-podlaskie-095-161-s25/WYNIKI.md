# ADR 0912 — Sadzawki, karta 526

Status częściowy. Wstrzymać integrację świata i trasy startowej. Baza 46b3010d2c zawiera 182c8836bd. Zastosowano siatkę ADR 0203 i potok ADR 0166. Brak bazowego świata. Dowody w artifacts/tile-podlaskie-095-161-s25 w tym worktree.

## Dane i pomiary

Ścieżka C: wskazuje na E:/kamion-wt/tile-podlaskie-095-161-s25. Zabrakło cache prep5 (check.log). Odtworzono prywatnie źródła z adresów przypiętych w indeksie WFS, bez nowego zapytania WFS i sieciowego ingest.py. Zamiast niego staging offline. XYZ do ASC bez interpolacji. SHA 15/15 zgodne (resume.log, asc.log). CheckOnly 0, DetachDerived początkowo 1 przez alias C:, potem 0 na ścieżce Git (private.log, stage.log). Prywatne derived i generated. Bez zmiany sources.authored.json.

build_region --offline-index 0. EPSG:2180 [766731,720127,768779,722175], kotwica [767755,721151,211.36]. Jednolity NMT 2018 PL-EVRF2007-NH, bez styków roczników, 189,68–231,89 m, 2049² bez luk. Orto 2024 8192² bez luk. SHA i bajty produktów w products.csv. Plan 19 210,4 m, graf 19 210,387 m, 127 węzłów i 126 krawędzi. Plan OSM 92 budynki WORKING_VALUE, generator wieloźródłowy 102. Różne metody liczenia.

## Ruch i szwy

19 przecięć EPSG:2180 w audit.log (W 2, E 2, S 8, N 7). Brak grafów sąsiednich, także karty 525. Zgodność dwustronna UNVERIFIED.

- S61 4184,612 m. S→N [767446.120,720127] → [767794.656,722175]. N→S [767779.820,722175] → [767429.917,720127]. Graf odrzuca jazdę pod prąd na obu. Odgałęzienie 1387570835 wychodzi na N przy X 767804,642. Brak połączenia S61 z DW662 wewnątrz pola. Nie dodano wjazdów na przecięciach wielopoziomowych.
- DW662 2145,442 m, oba kierunki między X 767009,409 na S i 767528,535 na N. Składowa 104 węzłów łączy oba szwy boczne z DW662. Trzy osobne małe składowe przy N wymagają sąsiada. Odległość obrysu od najbliższej osi 1,50–53,08 m, mediana 9,20 m. Nie dowodzi dostępu do bramy.
- PBF 261108 obejmuje bbox. Na drogach grafu brak tagów hgv, maxweight i construction, brak relacji zakazów. Nacisk osi 11,5 t na oznaczonych odcinkach. Dojazdy 283413859 i 705805824 tylko do celu. Oznakowanie, faktyczna przejezdność i budowy poza grafem UNVERIFIED.
- Obejrzano overlay.png i gis.png. Dwie poprzeczne drogi lokalne przecinają korytarz S61. Sześć próbek osi DW662 na orto, mediany przesunięcia od −5 do +4,5 m, bez automatycznej korekty. Bramy, przystanki i dominanty z kabiny UNVERIFIED. Bez przypisania wzorców zagród.

## Blokady i decyzja

check-route 0, 8 węzłów. build_world --context --refresh-restrictions po 763,646 s zakończony błędem w far_field.ring_sources. Brakuje 15 870 275 m² pokrycia PRG/BDOT w pierścieniu do 4200 m przy granicy, zakres [763555,722087.682,771955,725351]. Nie zmieniano wspólnego generatora. Powstało 64 High i 64 Low GLB, razem 611 461 904 B. Niepełne metadane odłożono do partial-generated, KRTG do dowodów poza game. 14 usterek spójności dróg w partial-generated/road_consistency_qa.json.

export-route 0, 1047 punktów, 2093 m. route_obstacles 1 na częściowych chunkach. Przy s=2018 m lokalnie [43,950.1] wykryto collision_fence i trzy elementy mostu. Dwie próbki bez nawierzchni. Trasa wyłącznie diagnostyczna. GIS 0. Cztery wskazane zestawy pytest 75 zaliczonych, 2 pominięte, 90,03 s. Szczegóły w world.log, export.log, route_obstacles.json, gis.log i tests.log.

Lider powinien ustalić obsługę zagranicznej części pierścienia i sprawdzić geometrię mostu przy północnym rozgałęzieniu. Potem ponowić budowę ze slotem heavy, test przeszkód i szwy z kartą 525. Import Win64 nieuzgodniony. High clear/overcast, przejazd, VRAM i tekstury oczekują. Brak odbioru playera.
