# ADR 0385 — DW676 w kaflu Supraśl 03

Status: proponowany. Odbiór etapu 4 prowadzi lider. Powiązane ADR 0203 i 0209.

## Zakres

Pole (3,1) obejmuje pełny prostokąt EPSG:2180 [783115, 597247, 785163, 599295].
Kotwica [784139, 598271, 147,95 m] używa NMT w PL-EVRF2007-NH. Karta zadania
wskazuje 0,040260 km² przecięcia z PRG Białegostoku. Zabudowę i BDOT wczytano
z powiatów 2061 (podstawowy) i 2002. Lokalny adapter uruchamia standardowy
generator w tej kolejności do czasu aktualizacji wspólnego rejestru przez lidera.

## Źródła i przejazd

Pin NMT 2025 korzysta ze wspólnych arkuszy planu etapu 4 na szwach N i W.
ORTO 2024 służy do porównania geometrii. Wygenerowane metadane zawierają
atrybucję GUGiK i © OpenStreetMap contributors (ODbL 1.0).
Trasę kontrolną zaplanowano po DW676 z zachodniego wlotu do szwu północnego.
Działka, oznakowanie na miejscu i przejezdność rzeczywistym zestawem mają
status UNVERIFIED. PZDW opisuje przebudowę ciągu do Supraśla. Bieżące
wykazy zarządcy nie zastępują odczytu znaków ani przejazdu próbnego.
[PZDW — przebudowa](https://www.pzdw.bialystok.pl/?p=10302),
[ograniczenia w tonażu](https://www.pzdw.bialystok.pl/?page_id=38),
[utrudnienia](https://www.pzdw.bialystok.pl/?page_id=36).

Odbiór szwów wymaga produktów dw676-suprasl-02, dw676-suprasl-04 i
bialystok-bagnowka-sowlany. Na wschodzie do dalszego planu przechodzą
Sezamkowa, Klasztorna, Poranna i Tęczowa. Dane węzłów i rzędne NMT z tej strony
są w tabeli seam-graph.csv.

[Dowody](../../artifacts/dw676-suprasl-03/).
