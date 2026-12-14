# DW676 Supraśl 02 — DO POPRAWY

## Warunki odbioru

1. codex-bialystok-integ2-s25 powinien dodać połączenia 01→02→03 w route_links.json i sprawdzić dostępność trasy z katalogu i menu. Obecnie 0 wystąpień kafla w route_links. Przejazd przez oba szwy, wysokości i kontakt opon pozostają UNVERIFIED. Sprawdzić zapory przy rondzie na wjeździe z 01 oraz ciągłość chodnika przy 03. Nie zmieniano wspólnych plików.
2. Sprawdzić lane_blind_end przy j:n5058710080 (lokalnie E 465,73 m, N 398,49 m). [Generator](road_consistency_qa.json) wykrył 15 przypadków, jeden na trasie. To sygnał do kontroli, bez potwierdzenia kolizji.
3. Po integracji ponowić import i VQA z krótszej ścieżki. [Import Win64](import-summary.txt) zakończył się OK dla Low i High, 64 chunki, 37 w korytarzu. Unity zgłaszało też DirectoryNotFoundException dla zasobów pakietów. Materiał asphalt_detail_photo pominięto z braku pliku.

## Pomiary w EPSG:2180

| Parametr | Przed eksportem | Po eksporcie |
|---|---:|---:|
| Długość trasy 02 | 2754,69 m | 2754,68 m |
| Punkty | 1378 | 1378 |
| Odstęp końców 01→02 | 0,537 m | 0,537 m |
| Odstęp końców 02→03 | 0,375 m | 0,189 m |

[Przed](seams.txt) · [Po i po scaleniu](current.txt). Są to odległości poziome. Na zachodzie obie trasy wskazują tę samą krawędź, na wschodzie różne odcinki drogi OSM 518601635. Prywatny build_world trwał 2027,1 s, powstało 130 GLB z far field. Eksport trasy pozostaje w artefaktach.

## High na Win64

Obejrzano 7 kamer × 2 pogody na scenie World_dw676-suprasl-02_High. Import i budowa pochodzą z poprzedniego WIP. Po scaleniu wykonano render. Jedyna poprawka regionu zmienia kolejność TERYT w region.yaml. Brak drugiej niezależnej serii przed/po i przebudowy po korekcie metadanych. Obie pogody przedstawiają ten sam świat.

![Najpierw clear, potem overcast. W każdej serii wylot, rondo, E, S, W, 517 m, 2238 m](overview.png)

### Rondo Kochana

Zdjęcie 42 z 5 maja 2024 r. pokazuje roboty i gruz na wyspie. W grze wyspa jest zielona, zapory zajmują część wjazdu. Zdjęcie z odległości 28,2 m od kamery nie potwierdza aktualnych ograniczeń.

![42 i clear](clear-42.png)
![42 i overcast](overcast-42.png)

### Wschodni wylot

Widać dwie jezdnie i pas rozdziału. Po prawej czerwony ciąg pieszy kończy się odsłoniętą pionową krawędzią. Zdjęcie 23 z 23 lipca 2023 r. pokazuje drogę z boku i zabudowę za ogrodzeniem. Dzieli je od kamery 241,9 m, więc nie rozstrzyga zgodności budynków.

![23 i clear](clear-23.png)
![23 i overcast](overcast-23.png)

Oba zdjęcia Rakoon, Wikimedia Commons, CC0 1.0. [Manifest i źródła](../../research/refs-dw676-suprasl-02/manifest.csv). Azymuty UNVERIFIED.

## Testy

[Po scaleniu](retest.log) 127 PASS, 5 FAIL wobec wcześniejszych 103 PASS, 5 FAIL przy innym liczebnie zestawie. Wszystkie cztery zestawy budżetowe zielone. Po uzgodnieniu TERYT z rejestrem (2002, 2061) powtórzono [etap 4](region.log), 10 PASS i 1 FAIL dla 03. Pozostałe problemy do przekazania integratorowi obejmują rejestr szwów Antoniuk–Bema, różnicę wysokości 0,213 m na DW678-01 i pięć próbek poza nawierzchnią na DW678-06.
