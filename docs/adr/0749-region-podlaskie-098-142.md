# 0749 — Serwy, pole podlaskie-098-142

Status częściowy. Karta 363, połączenie 15. Do decyzji lidera proponuję kafel kontekstowy bez tranzytu HGV. Nie włączać route_start do katalogu tras tranzytowych.

## Podstawa

W przypiętym OSM Geofabrik 261108 (© OpenStreetMap contributors, ODbL) way 39035558 na całym odcinku DK16 ma hgv=delivery i maxaxleload=8. Brak oneway, construction i relacji zakazu skrętu w eksporcie. To stan danych, aktualne oznakowanie i dopuszczenie konkretnego pojazdu UNVERIFIED. Sprawdzenie trasy działa w obie strony po pięciu węzłach mimo tych ograniczeń. Nie zmieniano uprawnień, overrides puste.

Przecięcia w EPSG:2180 zgadzają się do 0,001 m po niezależnym przycięciu PBF. Od południowej granicy pola 097-142 do W (772875, 681520.317) jest 353,376 m, dalej do N (774428.782, 683263) 2415,840 m, następnie w 098-143 do E (774923, 683868.999) 790,735 m. Na E i S bieżącej karty nie ma DK16. Zależność od karty 362 pozostaje otwarta. W i N mają pin NMT 2025 jak ten region. Brak gotowych grafów i rastrów sąsiadów do porównania, brak pinów E/S w tej rewizji.

## Wynik

Siatka ADR 0203 (-2,42), bbox [772875,681215,774923,683263], kotwica [773899,682239,135.88] w PL-EVRF2007-NH dla Z. NMT 2025 2049², orto 2024 8192², brak luk. Graf 47 węzłów i 45 krawędzi, 8643,954 m wobec 8644 m w planie. Obrysy BDOT10k 170 wobec 169 WORKING_VALUE, ponadto 28 OSM. Nie przypisano ręcznie wzorców zagród.

Trasa techniczna 1208 punktów. Analiza statyczna bez kolizji, przeszkód wizualnych i luk nawierzchni. Poza trasą lane_blind_end przy w355807579, 14 krawędzi poza główną składową. Widoczny na ortofoto boczny wjazd naprzeciw odgałęzienia przy (773837.463,682923.987) bez osi w grafie wymaga ustalenia funkcji. Bez potwierdzenia nie dodano drogi.

Win64, weryfikacja bram, przystanków, dominant, przejazdów i budżetów playera oczekują na uzgodnienie importu. Dowody w artifacts/tile-podlaskie-098-142-s25.
