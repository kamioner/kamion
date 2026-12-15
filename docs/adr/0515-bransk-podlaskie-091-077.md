# ADR 0515 — Brańsk, podlaskie-091-077

Karta 130, plan 106, siatka ADR 0203 (-9, -23). Propozycja wlotu do akceptacji lidera. Brak odebranego sąsiada.

## Decyzja

Trasa testowa prowadzi DK66 ulicą Armii Krajowej z zachodu na wschód przez rondo. Do powrotu potrzebny jest odrębny koniec na zachodzie. Dla kontroli szwów w EPSG:2180 używamy następujących przecięć osi OSM podlaskie-261108.

| Sąsiad | Droga | E | N | way |
|---|---|---:|---:|---:|
| 090-077 | DK66 wjazd | 758539 | 549490.553 | 696419267 |
| 090-077 | DK66 wyjazd | 758539 | 549497.968 | 696419265 |
| 092-077 | DK66 | 760587 | 549216.101 | 70398868 |
| 090-077 | DW681 | 758539 | 548501.623 | 99432527 |
| 091-078 | DW681 | 759525.526 | 550143 | 198331274 |

Na południu (091-076) brak przecięcia tych dwóch dróg. Ładować kontekst sąsiadów przed przejazdem. W grafie kierunkowym sumy długości krawędzi DK66 W→E i E→W wynoszą 2079,963 i 2080,987 m. DW681 N→W i W→N ma 2082,471 i 2128,441 m. Żadna sekwencja nie wymaga skrętu zabronionego przez siedem znalezionych relacji (pięć zakazów zawracania, dwa skrętu w lewo). W zrzucie OSM brak highway=construction/proposed w polu i brak hgv=no na tych ciągach. Na 17 odcinkach way DK66 występuje maxaxleload=10. Przed dopuszczeniem zestawu sprawdzić nacisk osi. Stan terenowy UNVERIFIED.

## Dane i konsekwencje

Bbox [758539,548095,760587,550143], kotwica [759563,549119,136.18]. NMT 2025 PL-EVRF2007-NH 123,26–142,99 m, 0 braków, R16 2049². ORTO 2024 8192² po 0,25 m. BDOT10k 2003 i LoD1/2. Zachowujemy obrysy i funkcje z generatora. 892 budynki gospodarcze i 643 jednorodzinne. Weryfikacja typologii Brańska 16–18 i 20 wymaga potwierdzenia materiałów przy Bindudze oraz wyspy i chodnika przy Armii Krajowej z kabiny. Bez ręcznego przypisywania elewacji. Kadry i zakresy QA są WORKING_VALUE.

Plan OSM 25,7228 km i 1888 budynków (WORKING_VALUE). Graf po filtracji 25,500856 km, 236 węzłów, 291 krawędzi, DK66 2472,987 m i DW681 2232,057 m. Wynik wieloźródłowy 1989 budynków nie jest pomiarem zmiany zabudowy w czasie.
