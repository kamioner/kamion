# Audyt pominiętych testów Win64

Gałąź `codex-skipped-tests-s25`. Punkt odniesienia `bb9ac9469`. Zestaw referencyjny pochodzi z dwóch plików XML w `source-main/`.

## Wynik Win64

| Tryb | Testy | PASS przed → po | Pominięte przed → po | Błędy przed → po | Nierozstrzygnięte przed → po |
| --- | ---: | ---: | ---: | ---: | ---: |
| EditMode | 1758 | 1636 → 1653 | 122 → 105 | 0 → 0 | 0 → 0 |
| PlayMode | 232 | 215 → 215 | 17 → 17 | 0 → 0 | 0 → 0 |

Dokładnie 17 przypadków przeszło z `Skipped` na `Passed`. Pozostałe zachowały status. Próba celowana EditMode objęła 239 przypadków, z których 141 zaliczono i 98 pominięto z powodu brakujących scen.

## Klasyfikacja

| Tryb | Powód | Mechanizm | Liczba referencyjna | Decyzja |
| --- | --- | --- | ---: | --- |
| EditMode | Brak scen regionów | `Assert.Ignore` | 98 | Zasadne dla checkoutu bez importu. Asercje otwierają wygenerowane sceny i sprawdzają spawny oraz kolizje na trasie. |
| EditMode | Pięć kafli `noStart`, po dwa przypadki zasłonięte przez brak sceny | `Assert.Ignore` | 10 | Zweryfikować ograniczenie długości trasy przed szukaniem sceny. ADR 0231 §5a i 0262. |
| EditMode | Brak wygenerowanych tekstur `car_grime_clean` i zależność od `car_grime` | `Assert.Ignore` | 6 | Testować kanał UV1 na izolowanym zestawie plików. Asercja UV0 potwierdza, że obie rodziny zestawów rozpoznaje rzeczywista specyfikacja. |
| EditMode | Brak zasobów natywnego importu WorldC | `Assert.Ignore` | 6 | Zasadne bez importu. Testy kontrolują szkło latarni, instancje kontaktu pojazdów, LOD i materiały pokładów. |
| EditMode | Brak importu kandydata WorldC, wymaganego przez test historycznego pola `garden_canopy_width` | `Assert.Ignore` | 1 | Zachować regresję zgodności importu starszych danych na syntetycznych rekordach ADR 0154. ADR 0163 wycofał emisję pola z generatora. |
| EditMode | Brak sceny dk65-07 | `Assert.Ignore` | 1 | Zasadne bez importu. Test sprawdza wysokość trasy na rzeczywistej jezdni. |
| PlayMode | WorldC niedostępny dla `SceneManager` | `Assert.Ignore` | 6 | Zasadne do czasu importu i rejestracji sceny. Testy przejazdu, szlabanu i odzyskiwania po opuszczeniu trasy. |
| PlayMode | Brak zarejestrowanych scen dk65-03 i dk65-04 | `Assert.Ignore` | 3 | Zasadne do czasu importu i rejestracji. Testy streamingu oraz krawędzi korytarza. |
| PlayMode | Zrzuty QA na żądanie | `Explicit` | 8 | Zasadne w zwykłym przebiegu. Metody są przeznaczone do wykonywania zrzutów. |

W grupie 139 pozycji było 131 przypadków `Assert.Ignore` i 8 `Explicit`. XML nie wykazał pominięć przez `Assume` ani warunek Android. Pierwsza, lokalna próba EditMode wykazała 28 dodatkowych pominięć przez brak TRAKT. Odtworzono prefab i materiały przez `TruckAssetBuilder.BuildBatch` przed porównywalnym pomiarem.

Kafle `noStart` to `bialystok-wygoda`, `dk65-monki-03`, `dk65-monki-05`, `monki-e` oraz `dw671-tykocin-02`. Po dwie pozycje na kafel sprawdzają istniejącą asercję ograniczenia długości trasy. Asercje scen, pozycji startu i kolizji nadal dotyczą regionów z samodzielnym startem.

## Zakres zmian

- `StartClearanceTests.cs` sprawdza dotychczasową asercję geometryczną `noStart` na danych katalogu. Dla regionów z samodzielnym startem nadal sprawdza scenę i jej kolizje.
- `CarPaintMaterialTests.cs` i `WorldPbrMaterials.cs` sprawdzają mapowanie kanałów przez tę samą implementację na alternatywnym katalogu plików. Test weryfikuje obecność plików według specyfikacji. Dekodowanie pikseli tekstur jest poza zakresem tej asercji.
- `GardenCanopyWidthTests.cs` wywołuje `InstanceImporter.Build` na dwóch syntetycznych rekordach w historycznym formacie. Zachowuje kontrolę prototypu, pozycji, grupy High, kompaktowego zapisu oraz szerokości w obu osiach.

## Dowody

- Pełne XML dla czterech przebiegów są w [before/tests](before/tests/) i [after/tests](after/tests/). [Porównanie wyników](porownanie-testow.txt) podaje sumy z XML. [Wykaz wszystkich 139 pominięć](pominięte-testy.csv) zawiera nazwę testu, mechanizm, komunikat, decyzję oraz status przed i po.
- Obejrzano cztery kadry DrivingLab na PC High, po jednym przed i po dla clear i overcast. Każdy ma 1920×1080. Nie stwierdzono widocznej zmiany kabiny, oświetlenia ani toru. Każdy przebieg raportuje 127 obiektów i 175 359 trójkątów. Znormalizowany RMSE wyniósł 0,000827 dla clear i 0,001124 dla overcast. [Clear przed](before/clear/cab-view-b-fov70.png), [clear po](after/clear/cab-view-b-fov70.png), [overcast przed](before/overcast/cab-view-b-fov70.png), [overcast po](after/overcast/cab-view-b-fov70.png), [metryki](porownanie-renderow.txt).
- Cztery bramki GIS (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`) dały 62/62 PASS w 56,00 s przez `wgpy.cmd`. [Log GIS](after/pytest-gis.txt).

## Następny krok dla lidera

Po reimporcie regionów i rejestracji scen w checkoutcie integracyjnym uruchomić pod slotem heavy `pwsh scripts/test.ps1 -Platform All -BuildTarget Win64`. W tym audycie pominięto reimport danych świata i ręczne przebiegi zrzutów `Explicit`. Weryfikacja 114 przypadków integracyjnych wymaga importu świata. Pozostałe osiem to zrzuty QA na żądanie.
