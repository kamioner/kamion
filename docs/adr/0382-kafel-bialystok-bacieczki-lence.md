# ADR 0382 — Białystok, Bacieczki / Leńce

Status proponowany do odbioru offline. Pole (-2,2), ADR 0203.

## Zakres
Zachowujemy pełny prostokąt 2048 × 2048 m w EPSG:2180. Przecięcie z granicą miasta z planu (prg-bialystok.geojson, transformacja 4326 → 2180) wynosi 9646,03 m² przy południowej krawędzi. Uproszczone granice powiatowe w Data/Admin dają 9627,23 m². Przycięcie do którejkolwiek z tych geometrii przerwałoby sieć poza miastem. Oba powiaty, 2061 i 2002, pozostają w generacji. Pin NMT 2025 i kotwica (773899, 600319, 129,77) w układzie wysokości PL-EVRF2007-NH.

## Przejazd kontrolny
Od S przez pięć krawędzi way 208195563 do n2185237523. Oś pokrywa widoczną na ortofoto drogę, BDOT10k wskazuje 6 m, OSM v12 asfalt bez oznakowania pasów. Brak danych o dopuszczalnej masie, skrajni i znakach. Wartości domyślne generatora nie przesądzają o legalności. HGV i działka UNVERIFIED. Bez zlecenia i samodzielnego startu do odbioru przez lidera.

## Konsekwencje
Lider weryfikuje połączenia z Bacieczkami Północ i dopiero potem włącza katalog, streaming i trasę. Punkty szwów oraz pomiary są w artifacts/bialystok-bacieczki-lence. Staging na C: odrzucony przez stage-tile. Produkty robocze pozostają pod offline w artefaktach, poza współdzielonym derived.
