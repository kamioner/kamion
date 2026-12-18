# ADR 0489 — Zambrów, podlaskie-071-089

Status proponowany. Karta 104, plan 178, siatka ADR 0203 (-29, -11), EPSG:2180 [717579,572671,719627,574719]. Kotwica XY [718603,573695]. Z 129,01 m z NMT 2025 PL-EVRF2007-NH.

## Wybór trasy

Do eksportu wg ADR 0166 wybrano DK66 W–S przez ronda, z osobnymi końcami dla powrotu. Filtr samego ref gubi rondo 97644647 bez numeru. Uwzględnić wspólne ref 63;66 i domyślną jednokierunkowość rond. Nie dopisywać sztucznego połączenia. DK63 stanowi drugą próbę. O wyborze trasy decyduje wygenerowany graf z ograniczeniami.

| Oś | Wlot W → wylot S (m) | Wlot S → wylot W (m) |
|---|---:|---:|
| DK63 | 1482,127 | 1509,463 |
| DK66 | 1707,592 | 1698,750 |

OSM Geofabrik 261108 © OpenStreetMap contributors ODbL. W przy E 717579 wlot N 573778,006, wylot 573786,319. S przy N 572671 DK63 E 717787,797, DK66 wylot E 718304,700 i wlot 718312,892. Brak przecięć tych osi z E i N. Pomiar po współrzędnych osi primary i primary_link, bez walidacji skrętów w silniku.

## Zabudowa i odbiór

GUGiK BDOT10k 2014 (kod powiatu), 1362 obrysy przecinają pole, 1330 centroidów wewnątrz. Zambrów 1282, Wola Zambrowska 13, Wola Zambrzycka 35. Wzorzec bloku 06/11 i parametry zagród pozostają WORKING_VALUE do porównania funkcji i obrysów z orto. Bez przypisania na podstawie samego ADMS_A.

Przed odbiorem sprawdzić szwy W z 070-089, S z 071-088, E z 072-089 i N z s8-zambrow-23, zapory przy aktywnych sąsiadach, unikalność ID kamer i komplet generated. Odbiór GIS i playera oczekuje.


## Wynik GIS 18.12
DK66 W–S 1703,24 m, 852 punkty. Spójność grafu DK66 42/42 węzły, DK63 35/38. Graf nie rozstrzyga legalności zestawu. W i S bez FAIL i UWAGA. E i N bez grafów w tej rewizji.
ADR 0295. Dla dróg lokalnych 97647613 i 244950678 odsunięcie 8 m (minimum, WORKING_VALUE) zamiast nominalnych 60 m usuwa przecięcia z DK66 bez zmiany osi. Pozostałe dwie pary przewidziane do rozcięcia w ResolveClosures. Import i otwieranie przy aktywnych sąsiadach wymagają testu. Nie zmieniano profilu wspólnego mimo dwóch estymat High > 2 mln.
