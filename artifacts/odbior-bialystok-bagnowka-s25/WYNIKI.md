# Białystok Bagnówka • DO POPRAWY

**Nie zatwierdzać przejazdu.** W samodzielnej scenie na południowym szwie ronda Pasławskiego widać zapory. Brakuje aktywnych połączeń w YAML i w zasobie JSON playera. Przejazd Win64 przez granice pozostaje UNVERIFIED.

## Wynik po wznowieniu

Scalono main do gałęzi zadania (800931878). Wykorzystano prywatny staging z poprzedniego WIP, bez ponownego generowania geometrii po scaleniu. [build_world](world.log) ukończony, 64 GLB, High/Low 737/369 MiB. [Eksport](export.log) 265 punktów, 528 m po zaokrągleniu, zgodny po normalizacji EOL. [Ponowny import Win64](po/import.txt) OK, High, 64 chunki, 7 w korytarzu. Wyniki dotyczą sceny w edytorze.

Jedyna korekta kafla w Data/Regions/bialystok-bagnowka/control_cameras_place.authored.json. Od współrzędnych EPSG:2180 odjęto (782091, 596223). Do powtórnego importu użyto -ControlCameras z [kamery.json](kamery.json). [Skrypt](kamery.py) aktualizuje cztery wpisy na podstawie authored i R16. Nie sprawdzono kolejnej pełnej regeneracji.

| PC High 2340 × 1080 | Przed | Po | Kamery poza kaflem |
|---|---|---|---|
| clear | [59 PNG](przed/clear.jpg) | [59 PNG](po/clear.jpg) | 4 → 0 |
| overcast | [59 PNG](przed/overcast.jpg) | [59 PNG](po/overcast.jpg) | 4 → 0 |

Przejrzano plansze wszystkich 236 klatek. Na północy kamera pokazuje trawę i zaporę. Sprawdzić przebieg piaszczystej Węgorzewskiej 1155221148 w scenie łączonej. Na wschodzie widać drogę przy lesie, na zachodzie zabudowę i przejście dla pieszych.

## Porównanie

Po lewej referencje, po prawej render. Wiersze pokazują rondo, zabudowę Chełmońskiego i układ dróg. Kierunki zdjęć UNVERIFIED, porównanie cech okolicy. Na rondzie widać wyspę i oznakowanie, ale za barierą są pola zamiast zabudowy przy dalszych ramionach. Sprawdzić po dołączeniu Pieczurek. Przy Chełmońskiego są ogrodzenia i strome dachy, elewacje są bardziej jednolite niż na zdjęciach. Nie przesuwać osi na podstawie tych kadrów.

![Clear](pary-clear.jpg)
![Overcast](pary-overcast.jpg)

Zdjęcia Rakoon, CC0, Wikimedia Commons [101193326](https://commons.wikimedia.org/?curid=101193326) i [101193329](https://commons.wikimedia.org/?curid=101193329). G1 z research/refs-bialystok-bagnowka, ortofotomapa GUGiK 2024, osie © autorzy OpenStreetMap ODbL 1.0, wyłącznie QA.

## Szwy i zadania dla codex-bialystok-integ2-s25

[Graf](szwy.csv) daje 55/55 zgodnych XY i identyfikatorów OSM. Dla 32 par z wysokością różnica wynosi 0 m. To pomiar węzłów, ciągłość nawierzchni i kolizje pozostają do sprawdzenia.

| Granica | Sąsiad | XY i OSM | Z |
|---|---|---|---|
| W | bialystok-wygoda | 23/23 | brak Z sąsiada |
| S | bialystok-pieczurki | 13/13 | 13/13 |
| E | bialystok-bagnowka-sowlany | 5/5 | 5/5 |
| N | dw676-suprasl-02 | 14/14 | 14/14 |

1. Uzupełnić Z Wygody. Zweryfikować cztery wpisy UNVERIFIED z route_links.bialystok-candidates.csv, podłączyć potwierdzone odcinki w route_links i odświeżyć zasoby playera. Sprawdzić dostępność sąsiadów w katalogu. Menu, katalog i linki pozostawiono bez zmian.
2. Przejechać w Win64 od Pieczurek wlotem 542953705 przez łuk 558751009 i zjazd 542953700 na 249688956 do Wygody. Zachować osobne przecięcia 532791883 i 623065485. Sprawdzić zapory, uskoki i tor naczepy. Osobno sprawdzić lokalne szwy E i N.
3. [QA dróg](road_consistency_qa.json) wykryło 31 lane_blind_end i 2 obstacle_in_lane poza trasą, na trasie 0. Sprawdzić oba zgłoszenia przy północnej granicy przed odbiorem.

## Testy

[Po scaleniu](retest.txt) 97 PASS, 1 FAIL. Wszystkie cztery zestawy budżetowe zielone, w tym 0238 (wcześniej błąd mediany). test_bialystok_full.py::test_city_membership_and_seams pokazuje pierwszą różnicę w polu właściciela szwu Antoniuk–Bema. Integrator powinien uzgodnić wspólny CSV z generatorem i ponowić test. Wcześniejszy przebieg 78 PASS i 1 FAIL miał inny zakres.
