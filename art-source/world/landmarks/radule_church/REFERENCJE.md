# Kościół w Radulach — rejestr referencji

| Materiał | Autor / źródło | Licencja | Użycie |
|---|---|---|---|
| Obrys BDOT10k `2C9A9AB4-4564-0F0D-E053-CA2BA8C04DCD` | GUGiK, powiat 2002, wersja 2024-09-23, `PL.PZGiK.335.BDOT10k.2002__OT_BUBD_A.gpkg` | Dane otwarte GUGiK, zasady w `docs/LICENSES.md` | Identyfikator, 1 107,01 m² i kotwica w centroidzie |
| LoD2, 2017, `2002_N-34-106-D-a-1-4.gml` | GUGiK, `Data/SourceManifests/gugik-lod2-2017-2002.json` | CC BY 4.0 | Lokalne powierzchnie względem podstawy modelu. Najniższa połać 6,00 m, kalenica główna 20,75 m, latarnia 24,68 m |
| LoD1, 2024 i NMT 2025 | GUGiK, `2002_lod1_2024.zip`, `83184_1736193_N-34-106-D-a-1-4.asc` | LoD1: CC BY 4.0. NMT: dane otwarte GUGiK | Wariant bazowy 12,03 m, osadzenie kontrolne na NMT |
| Ortofoto RGB, 2024, 0,25 m | GUGiK, `81425_1380337_N-34-106-D-a-1-4.tif` z zestawu D67 etap 1 | Dane otwarte GUGiK | Jasnoszary dach, sześcioboczna latarnia z rozchylonymi narożami, położenie otwartej dzwonnicy przy północno-zachodnim narożu |
| [Radule kościół.JPG](https://commons.wikimedia.org/wiki/File:Radule_ko%C5%9Bci%C3%B3%C5%82.JPG) | Robert Wielgórski, 2014-05-17 | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | Dzwonnica, krzyż między zwężającymi się żebrami, trzy wąskie otwory od drogi. Miniatura dowodowa pomniejszona i z zachowaniem tej licencji |
| [8017 February 2022 in Podlaskie Voivodeship.jpg](https://commons.wikimedia.org/wiki/File:8017_February_2022_in_Podlaskie_Voivodeship.jpg) | Rakoon, 2022-02-15 | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Dzwonnica i korona latarni od wschodu. Miniatura Commons 960 px |
| [20230916 175706 September 2023 in Podlaskie Voivodeship.jpg](https://commons.wikimedia.org/wiki/File:20230916_175706_September_2023_in_Podlaskie_Voivodeship.jpg) | Rakoon, 2023-09-16 | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Widok z S8 od zachodu. Fotografia potwierdza drugi zestaw otworów, blachę dachu i światło między żebrami |
| [OSM way 224157807](https://www.openstreetmap.org/way/224157807) | OpenStreetMap, wersja 13 w ekstrakcie Geofabrik 2026-11-08 | ODbL 1.0 | Identyfikacja budynku jako kościoła parafialnego pw. Matki Bożej Królowej Męczenników i powiązanie ze zdjęciem z 2014 r. |
| [Opis poświęcenia kościoła](https://diecezja.lomza.pl/poswiecenie-kosciola-i-oltarza-w-radulach/) | Diecezja Łomżyńska, 2023-03-16 | Publiczny opis, wykorzystano informację o wymiarze | Wysokość dzwonnicy 32 m |

Ortofoto i zdjęcia służą do porównania. Model używa współdzielonych zestawów PBR ze skanów CC0. Oryginały zdjęć, pomniejszenia i wycinek ortofoto są w katalogu dowodów `codex-hero-raduly-s25/referencje/`. Na zdjęciach z 2014 i 2022 r. dolne krawędzie lancetów wypadają blisko gzymsu, a ich głowy są schodkowe. Wymiary lancetów, obróbek, cokołu, korony i detale dzwonu oraz komina to `WORKING_VALUE`. Jasna nawierzchnia przy wnęce od południa na ortofoto sugeruje wejście od dziedzińca. Położenie dwuskrzydłowych drzwi, stolarka i układ schodów pozostają `UNVERIFIED`.

## Osadzenie modelu wyjściowego

Próbki z arkusza GUGiK NMT 2025 przy wierzchołkach obrysu BDOT10k (najbliższa komórka) dają minimum 142,55 m, medianę 143,49 m i maksimum 145,00 m. Override `foundation_grading` ogranicza lokalne wybrzuszenia przy fundamencie do cięcia 0,55 m z zanikiem w ciągu 5 m od obrysu. Docelowy prześwit cokołu 0,12 m i parametry cięcia są `WORKING_VALUE`. Widoczność za ekranami S8 w pełnej scenie jest `UNVERIFIED`.

## Runda 2

Zachowano obrys i kształt dachu GUGiK. Portal, daszek, stopnie, dwa okna portalu oraz dodatkowe okna boczne są interpretacją architektoniczną `UNVERIFIED`. Układ dojścia i przebieg części ogrodzenia od ulicy oszacowano z ortofoto. Zdjęcie z 2014 r. uzasadnia murowane słupki i prześwit przęseł. Wysokości stacji ogrodzenia pobrano z rastra wysokości kafla `s8-09` z rozdzielczością 1 m, względem mediany w wierzchołkach BDOT. Wymiary detali, podziały pokrycia i lokalizacja odpływów są `WORKING_VALUE`. Skany PBR i warstwa zacieków pochodzą ze współdzielonych zestawów projektu. [Licencje](../../../../docs/LICENSES.md#kościół-w-radulach-s8-09).

## Kontakt cokołu (B-255)

Na archiwalnej siatce po profilowaniu najniższy punkt obrysu leży 1,539 m pod kotwicą. Cokół w obu LOD schodzi do 1,55 m (zaokrąglenie w górę do 0,05 m, `WORKING_VALUE`). Położenie kotwicy i nadziemny profil elewacji wynikają z dotychczasowych danych.
