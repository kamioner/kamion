# ADR 0489 — Zambrów, podlaskie-071-089

Status proponowany. Karta 104, plan 178, siatka ADR 0203 (-29, -11), EPSG:2180 [717579,572671,719627,574719]. Kotwica XY [718603,573695]. Z oczekuje na NMT 2025 PL-EVRF2007-NH.

## Decyzja do weryfikacji po stagingu

Jako próbę wg ADR 0166 wybrać DK66 W–S przez ronda, z osobnymi końcami dla powrotu. Filtr samego ref gubi rondo 97644647 bez numeru. Uwzględnić wspólne ref 63;66 i domyślną jednokierunkowość rond. Nie dopisywać sztucznego połączenia. DK63 stanowi drugą próbę. O wyborze trasy decyduje wygenerowany graf z ograniczeniami.

| Oś | Wlot W → wylot S (m) | Wlot S → wylot W (m) |
|---|---:|---:|
| DK63 | 1482,127 | 1509,463 |
| DK66 | 1707,592 | 1698,750 |

OSM Geofabrik 261108 © OpenStreetMap contributors ODbL. W przy E 717579 wlot N 573778,006, wylot 573786,319. S przy N 572671 DK63 E 717787,797, DK66 wylot E 718304,700 i wlot 718312,892. Brak przecięć tych osi z E i N. Pomiar po współrzędnych osi primary i primary_link, bez walidacji skrętów w silniku.

## Zabudowa i odbiór

GUGiK BDOT10k 2014 (kod powiatu), 1362 obrysy przecinają pole, 1330 centroidów wewnątrz. Zambrów 1282, Wola Zambrowska 13, Wola Zambrzycka 35. Wzorzec bloku 06/11 i parametry zagród pozostają WORKING_VALUE do porównania funkcji i obrysów z orto. Bez przypisania na podstawie samego ADMS_A.

Przed odbiorem sprawdzić szwy W z 070-089, S z 071-088, E z 072-089 i N z s8-zambrow-23, zapory przy aktywnych sąsiadach, unikalność ID kamer i komplet generated. Odbiór GIS i playera oczekuje.
