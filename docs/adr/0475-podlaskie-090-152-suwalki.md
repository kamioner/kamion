# ADR 0475 · Suwałki, podlaskie-090-152

16.12.2026 · Karta 90 · GIS zbudowany, odbiór Win64 wstrzymany

## Decyzja

Stosujemy siatkę ADR 0203 (−10, 52) i kontrakt regionu ADR 0166. EPSG:2180 [756491, 701695, 758539, 703743], początek [757515, 702719, 179,6 m PL-EVRF2007-NH]. Powiat 2063, gmina 2063011. Punkt ADMS_P leży w polu południowym. Powierzchnia SIMC 0977456 w polu UNVERIFIED.

Trasą kontrolną jest DW655 S→N przez skrzyżowanie z DW662. OSM 297398462 → 596652287. Wymaga kontekstu sąsiadów. Nie zmieniamy przebiegu, grafu ani zakazów. Zestaw 8 kamer szwów i 5 kontroli planu ma parametry WORKING_VALUE. Brak ręcznych zmian zabudowy.

## Źródła i wynik

OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. GUGiK BDOT10k GPKG 2063, LoD1 2024 i LoD2 2017, GRID1 EVRF 2025 i ortofoto 2024 po 4 arkusze. Atrybucje, SHA i status prawny wg Data/SourceManifests. Zachować LEGAL_REVIEW_REQUIRED tam, gdzie wskazuje manifest. Indeks offline prep3, pin w sources.authored.json. NMT bez braków, 165,97–193,34 m. Graf 951 węzłów i 1144 krawędzie. Obrysy 1915 BDOT10k i 179 OSM. Typologia Suwałk 13–15 oraz 20–21 pozostaje hipotezą dla elewacji.

| Szew | DW | OSM | X EPSG:2180 | Ruch względem pola | Pasy | Z terenu m |
|---|---|---:|---:|---|---:|---:|
| S | 655 | 297398462 | 758343,399 | oba | 2 | 176,07 |
| N | 655 | 596652287 | 756684,559 | oba | 2 | 185,17 |
| S | 662 | 262845699 | 757047,596 | wjazd | 2 | 179,20 |
| S | 662 | 1323727640 | 757031,737 | wyjazd | 2 | 179,23 |
| N | 662 | 692546857 | 758121,793 | wjazd | 1 | 185,78 |
| N | 662 | 692546861 | 758131,950 | wyjazd | 1 | 185,75 |

Y na S wynosi 701695, na N 703743. Test grafu w obie strony przeszedł dla obu DW. Pięć relacji no_u_turn. Na 86 drogach grafu OSM maxgcweightrating:hgv=18, w tym Klonowa. Na 43 drogach DW662 maxaxleload=11.5. Na 29 drogach eksportu brak tagów ograniczenia HGV i robót w badanym wyciągu. Znaki, bieżące roboty i legalność przejazdu UNVERIFIED.

## Warunki odbioru

- Przy S dwa odcinki od n6083478756 [757842,875, 701696,043] do granicy, w672617279 i w793001321, mają 1,057 i 1,371 m. Zapory przecinają się pod kątem 31°. Limit scalenia wynosi 25°. Odległość ustawiana wg ADR 0295 ma minimum 8 m, a importer ogranicza ją do 80% długości. Przesunięcie nie rozdzieli zapór. Potrzebna decyzja lidera o obsłudze wspólnego rozwidlenia w WorldEdgeBuilder. Zachować obie drogi.
- DW655 S→N ma 0 trafień przeszkód. Punkt 518 na w681845008, EN [553,327 m, −35,478 m], wypada 0,780 m od siatki kolizji. Ostatni punkt przy N wypada 0,00062 m od niej. Sprawdzić tor i ciągłość w playerze przed odbiorem. DW655 N→S ma braki wyłącznie na końcach.
- Pary W 089-152, E 091-152, S 090-151 (karta 86), N 090-153 czekają na produkty. Sprawdzić niweletę, kierunki, pasy, pobocza i otwieranie zapór po obu stronach. Odbiór High clear/overcast i wydajność wymagają uzgodnionego importu Win64.

Dowody i produkty prywatne opisano w artifacts/tile-podlaskie-090-152-s25/WYNIKI.md w katalogu lidera.
