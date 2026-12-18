# ADR 0538 — Szczuczyn, podlaskie-070-120

Status proponowany. Karta 153, siatka ADR 0203 (-30, 20), region według ADR 0166.
W EPSG:2180 pole [715531,636159,717579,638207], kotwica (716555,637183).
Zachować pin NMT 2025 PL-EVRF2007-NH, orto 2024 i BDOT10k 2004 (TERYT powiatu).

## Decyzja do zatwierdzenia

Proponuję wlot z podlaskie-070-119 i przejazd na północ do podlaskie-070-121.
Współrzędne przecięć osi z bbox z podlaskie-261108 © OpenStreetMap contributors (ODbL).
To kandydaci do dopasowania w grafie. Nie łączyć obu jezdni w jeden portal.

|Kierunek|Wlot XY, way|Wylot XY, way|
|---|---|---|
|S → N|716196.593, 636159 · 253844038|716015.813, 638207 · 375764601|
|N → S|715994.546, 638207 · 253844019|716175.802, 636159 · 253844047|

S61 nie przecina W (069-120) ani E (071-120). Na N kontrolować trzeci pas zjazdowy na północ i zanikający na południe. Na S po dwa pasy. Sprawdzić niweletę czterech odcinków bridge=yes (253844022, 253844026, 253844023, 253844059). Na 13 odcinkach motorway, oneway=yes, maxaxleload=11.5, maxspeed:hgv=80, toll:hgv=yes, maxheight=default. Brak tagu budowy i bezpośredniego zakazu HGV w tych way. Relacje, znaki, wysokości i legalność trasy UNVERIFIED.

Szwy w grze wymagają odbioru z sąsiadami. Nie przypisywać wzorca 01 ani wieży z samej obecności punktu ADMS_P. Odbiór wymaga zgodności funkcji BDOT i obrysu na orto.

## Kontrola źródeł

Kotwica Z 140,75 m z siatki NMT. Na orto S61 biegnie przez pola na zachód od zabudowy. W OT_BUBD_A 326 obrysów przecina pole, 292 leżą w całości wewnątrz, a 310 ma w nim centroid. Dla kontroli liczby z planu używać centroidów. Wśród tych 310 jest jedna kaplica, co nie potwierdza dominanty 01.
## Wyjątek źródłowy 18.12.2026

W prywatnym stagingu przy odczycie OT_SKRP_L powiatu 2004 w streetscape/sources.py
stosuję authored_override dla tego pola. Filtr SQL wyklucza LOKALNYID
76394b11-a824-11ef-aca1-b8ca3aa2e5c2 i 7639c040-a824-11ef-b432-b8ca3aa2e5c2.
Obie geometrie to LineString z jednym punktem (FID 352 i 356, invalid.log).
GEOS odrzuca warstwę przy deserializacji WKB. Brak podstaw do dopisania drugiego punktu.
Archiwum i graf bez zmian. Przy regeneracji od zera potrzebny filtr z dowodów
(authored_overrides.py) lub poprawka wspólnego czytnika przez lidera.

## Wynik GIS 18.12.2026

Wlot roboczy od końca trasy 070-119. S61 4170,717 m, dwie rozdzielone jezdnie.
Kontrola grafu S→N i N→S przeszła (7 i 8 węzłów). Relacja 4050106 dotyczy innych dróg.
KRTG wykazuje 13 krawędzi S61 poza główną składową lokalną. Nie ma połączenia
z ulicami miasta wewnątrz kafla. Sprawdzić routing między kaflami przed udostępnieniem.
W prywatnym świecie są 4 przejścia ADR 0275 z sąsiadami N i S.
Kontrola obu torów nie wykazała przeszkód. Dwa końce N→S wypadają poza rdzeniem.
Przy N pozostają P-7b i kontrola pasa way 253844104. Odbiór Win64 oczekuje.
