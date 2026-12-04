# B-209 · karta dojazdu HGV do magazynu przy DK8

**Odbiór karty offline: wykonany. Odbiór obu zleceń: otwarty.** Dotyczy `etap5-tam` i `etap5-powrot` z katalogu zleceń. Magazyn to budynek OSM w1246216306, kafel `dk8-korycin-10`. Drugim końcem jest zaplecze gastronomii przy n12544025166, kafel `dk8-korycin-03`. W obu definicjach `surveyAccepted=false`. [Katalog](../../../game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json)

## Pomiary placów

Współrzędne E/N są w EPSG:2180. Przekroje zdigitalizowano na lokalnych arkuszach ortofotomapy GUGiK 2024, 0,25 m/px. Liczby opisują widoczne krawędzie na zdjęciu. Dokładność położenia krawędzi w terenie, cień i przesunięcie rzutów nadziemnych pozostają `UNVERIFIED`. Dowody PNG przed i po naniesieniu pomiarów oraz współrzędne wszystkich końców odcinków są w `artifacts/codex-b209-s25/`. [Arkusze](arkusze.csv) · [Pliki i sumy SHA-256](cache.csv)

| Miejsce | Wynik z ortofoto | Odbiór |
|---|---|---|
| 10, południowy wjazd od w151082706 | Widoczny otwór **14,1 m**, od (772544,00 / 616178,25) do (772540,00 / 616164,75). Środek otworu 3,0 m od osi OSM. | Główny kandydat. Położenie słupków, czynne światło bramy, tor skrętu, zgoda, oznakowanie, wysokość i nośność `UNVERIFIED`. |
| 10, północne dojście od w151082706 | Przekrój **9,9 m**, od (772584,75 / 616262,25) do (772581,25 / 616253,00). | Na zdjęciu ciemna linia przecina dojście. Ciągłość i możliwość użycia jako drugiej bramy `UNVERIFIED`. Nie zakładać przejazdu na wylot. |
| 10, obszar składu | Przekroje przez widoczny obszar ok. **130,25 m E–W** i **90,0 m N–S**. Zachodni pas między składowanym materiałem ma zaznaczony prostokąt próbny **7,25 × 36,25 m**. | Dłuższe przekroje przecinają składowiska i zabudowę. Wolne miejsce, ruchome przeszkody, nośność, pochylenie i lokalizacja doku `UNVERIFIED`. |
| 03, plac przy w1009086343 | Widoczne gardło od strony placu **16,7 m**. Przekroje widocznego placu **71,0 m** i **26,75 m**. | Część krawędzi w cieniu drzew. Czynne światło wjazdu i skrajnia całej drogi, dostęp na załadunek, dok i tor manewru `UNVERIFIED`. |

### Próba cofania na kaflu 10

Wariant `WORKING_VALUE` dla zestawu ustawionego prosto przodem na północ. Przód cofa się z (772572,50 / 616217,50) do (772572,50 / 616201,25), czyli o **16,25 m**. Dla obrysu **16,47 × 2,55 m** obwiednia przesunięcia ma **32,72 × 2,55 m**. Mieści się w prostokącie od narożnika NW (772569,00 / 616219,25) do SE (772576,25 / 616183,00) z ok. **2,23 m** po zachodniej i **2,48 m** po wschodniej stronie według zdjęcia. Próba dotyczy prostej cofki wewnątrz placu. Ustawienie zestawu, skręt do bramy, cofanie z łamaniem naczepy do stanowiska, lusterka, przeszkody i przejazd przodem z powrotem do drogi są `UNVERIFIED`. W odbiorze kierowca ma ustawić zestaw wewnątrz placu i wyjechać przodem. [Wymiary zestawu](../../../docs/VEHICLE_REFERENCE_DATA.md)

## Oba kierunki i nacisk

| Oferta | Przebieg do próby w grze |
|---|---|
| `etap5-tam` | Od punktu parkingu n2394570053 po w1009086343 do DK8 na n2394570045. Skręt w prawo w stronę Korycina, przez 03 → 10. W lewo na w151082706 przy n9560826318. Dojazd od północy do południowego otworu, skręt w lewo i ustawienie na placu. |
| `etap5-powrot` | Wyjazd przodem przez południowy otwór. W prawo na w151082706 do n9560826318. W prawo na DK8 w stronę Rybnika, przez 10 → 03. W lewo przy n2394570045 na w1009086343 do punktu parkingu. |

Obie skierowane trasy mają **11 781,13 m** osi OSM od n2394570053 do rzutu środka otworu na w151082706 (772539,25 / 616172,67). W jedną stronę składa się na to 113,32 m drogi do parkingu, 11 141,40 m DK8 i 526,42 m lokalnego asfaltu. Bez odcinków wewnątrz obiektów. Łańcuch wykorzystuje sześć dwukierunkowych ways DK8: 337082099, 337082094, 99899579, 99899994, 337082087, 337082082. Zgodność z siedmioma planowanymi szwami w każdym kierunku: odległość ich punktów od wyznaczonej osi maks. **0,042 m** w danych. Na użytych ways/węzłach i w przecinających je relacjach nie znaleziono zakazu zmieniającego przebieg tej próby w migawce. Oznakowanie, możliwość lewoskrętów i dopuszczenie HGV w terenie są `UNVERIFIED`. [Migawka OSM 08.11.2026](../../SourceManifests/osm-geofabrik-podlaskie.json) · [Szwy](szwy.csv) · [Inwentarz HGV](hgv.csv)

- Na wszystkich sześciu ways DK8 widnieje `maxaxleload=11.5`, równy progowi planera 11,50 t/oś. W limicie mieści się na płaskim statyczny model **Cargo24t** (ciągnik 4×2 z naczepą tridem, środek ładunku pośrodku przestrzeni). Masa zestawu **38,50 t**, przód **7,05 t**, napęd **9,71 t**, grupa naczepy **21,73 t**, średnio **7,24 t/oś** przy równym podziale. Nacisk maksymalny pod obciążeniem dynamicznym i rozkład na poszczególnych osiach naczepy pozostają `UNVERIFIED`. Dojazdy w1009086343 i w151082706 nie mają w migawce liczbowego limitu nacisku. Ich nośność i kontrola znaków pozostają `UNVERIFIED`. [ADR 0164](../../../docs/adr/0164-tagi-limitow-ciezarowki-w-grafie-drog.md) · [Dane pojazdu](../../../docs/VEHICLE_REFERENCE_DATA.md)
- Boczne w244405897 (10 t) i w151082758 (8 t) odrzucono dla 38,50 t i dla progu planera 40 t. Nie stosować leśnego skrótu w231038660 (`motor_vehicle=forestry`) ani drogi gruntowej w229144363 wzdłuż wschodniej strony magazynu. [Inwentarz HGV](hgv.csv)

## Odbiór po buildzie #12

- Na istniejącym imporcie High obsadzić kamery kabinowe i z góry przy obu wjazdach, obu skrzyżowaniach z DK8 oraz nad pasem cofania. Porównać ujęcia `clear` i `overcast` przed i po ewentualnej korekcie. Przejechać pełną trasę w obu kierunkach z `Cargo24t`, sprawdzić siedem przejazdów przez szwy, działanie planera w trybie zlecenia bez rozluźniania limitów oraz kolizje, nawierzchnię, tor skrętu i manewry u obu końców. Dokończyć odbiór dopiero po potwierdzeniu skrajni 4,00 m dla modelu, dojazdu HGV, znaków, nośności, zgód i stanowiska obsługi. Akceptować każdy kierunek osobno.
- Ta karta nie wymaga regeneracji kafli. Kafle 03–10 są zakresem jazdy odbiorowej. Jeśli po oględzinach potrzebne będą korekty placów/dojazdów na końcach, pierwsze do odświeżenia są `dk8-korycin-03` i `dk8-korycin-10` po wprowadzeniu udokumentowanych `authored_overrides`.
- Źródło rastra: GUGiK (geoportal.gov.pl), arkusze `N-34-95-C-c-4-4` (10) i `N-34-107-A-b-3-3` (03). Piksele pozostają w dowodach poza gitem. Geometria osi i identyfikatory: © OpenStreetMap contributors, ODbL 1.0. [Rejestr licencji](../../../docs/LICENSES.md)
