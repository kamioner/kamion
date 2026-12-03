# B-183 · Kontrakt pogody i przyczepności

Status: propozycja do wdrożenia po buildzie #12. Odbiór offline obejmuje kontrakt i [fixture](../../tests/weather/fixtures/b183.json).
Próba Unity i kalibracja ciężarówki na mokrym asfalcie pozostają `UNVERIFIED`.

## Stan zastany

- `EnvironmentLighting.Apply` prowadzi do zapisu `_KamionWet` przez `WorldAtmosphere`. Kanał .x przyjmuje `LightingPreset.wetness` lub `rq_wet`. `WorldPBR` wywołuje `KamionWetSurface`, które stosuje film, zmianę albedo i gładkości oraz maskę zagłębień dla kałuż. W standardowych clear i overcast .x wynosi 0. [ADR 0080](../adr/0080-lighting-atmosphere-r10.md)
- `TruckGlass.WindscreenWetness` używa tego samego .x dla filmu i kropel przedniej szyby. `TruckAudioController.CabMechanisms` odczytuje .x w momencie startu cyklu i od 0,25 wybiera mokry klip, jeżeli jest dostępny. Progowa wartość to `WORKING_VALUE`. [ADR 0341](../adr/0341-szyba-kabiny-odbicie-deski-brud-wycieraczki.md) · [ADR 0355](../adr/0355-wycieraczki-i-pisk-hamulca-serwisowego.md)
- `RegionImporter.SurfaceKindOf` oznacza asfalt regionu jako `DryAsphalt`. `UnityGroundQuery` przechowuje właściwości materiału w pamięci podręcznej collidera i przekazuje `GroundHit.FrictionScale` do modelu opony. Mokra płyta z `DrivingLabLayout` dostaje lokalnie `WetAsphalt` w `DrivingLabSceneBuilder`. Mnożniki tarcia z `SurfaceTable`: 1,00 i 0,625 (`WORKING_VALUE`). To skale względem opony referencyjnej, a nie współczynniki μ z pomiaru. [B-079](B-079-GRIP.md) · [Etap 4](../03_ETAPY_I_BRAMKI.md#etap-4--pipeline-świata-na-22-km)

## Proponowany kontrakt

Stan symulacji udostępnia trzy niezależne wartości z zakresu 0–1. `precipitation` opisuje bieżący opad, `road_wetness` film wody na nawierzchni, a `glass_wetness` zwilżenie przedniej szyby przed uwzględnieniem lokalnego wytarcia. Fixture podaje gotowe próbki stanu. Tempo zwilżania, wysychania, wpływ rozbryzgu i kalibracja dla innych nawierzchni pozostają `UNVERIFIED`.

1. **Nawierzchnia.** Przekazać `road_wetness` do kanału .x `_KamionWet`. Oświetlenie clear/overcast jest niezależnym wejściem. Kałuże nadal zależą od parametrów materiału i maski zagłębień.
2. **Szyba.** Przekazać `glass_wetness` do filmu i kropel przedniej szyby. Fazę i wytarcie nadal określa zegar piór. Przy zerowej wilgotności szyby widoczny może pozostać niezależny brud.
3. **Dźwięk.** Na starcie cyklu wybrać mokry klip przy `glass_wetness >= 0.25`, z dotychczasowym powrotem do suchego klipu przy jego braku. Zachować wybór przez oba suwy i osobny stuk parkowania. Próba zakłada dostępność pary klipów. Opad sam nie uruchamia piór.
4. **Przyczepność.** Dla asfaltu regionu interpolować skalę szczytowego tarcia pomiędzy wartościami tabeli dla suchego i mokrego asfaltu: `dry + (wet - dry) * road_wetness` (`WORKING_VALUE`). Stosować na każdym trafionym kontakcie koła po odczycie bazowych właściwości collidera, dla ciągnika i naczepy. Mokra płyta zachowuje skalę `WetAsphalt`. Fixture porównuje skalę tarcia, bez modelowania oporu toczenia ani akwaplanacji.

## Macierz odbioru

Wiersze reprezentują punkty kontrolne, a nie czasy od rozpoczęcia opadu. Pierwsze pięć stosuje ten sam typ kolizji asfaltu regionu. Wejścia liczbowe i interpolacja są `WORKING_VALUE`. Dla szyby kolumna podaje intensywność warstwy przed maską piór, a dla audio wybór przy kolejnym starcie suwu.

| Stan | Opad / droga / szyba | Shader nawierzchni (.x) | Warstwa mokrej szyby | Klip piór | Skala tarcia |
|---|---|---:|---:|---|---:|
| Sucha droga | 0 / 0 / 0 | 0 | 0 | suchy | 1,00 |
| Początek opadu | 1 / 0 / 1 | 0 | 1 | mokry | 1,00 |
| Opad na mokrym asfalcie | 1 / 1 / 1 | 1 | 1 | mokry | 0,625 |
| Mokra droga po deszczu, osuszona szyba | 0 / 1 / 0 | 1 | 0 | suchy | 0,625 |
| Droga schnie, na szybie pozostała woda | 0 / 0,5 / 0,5 | 0,5 | 0,5 | mokry | 0,8125 |
| Mokra płyta labu, sucha pogoda | 0 / 0 / 0 | 0 (własny materiał płyty) | 0 | suchy | 0,625 |

W parach „początek opadu / sucha droga” i „opad na mokrym asfalcie / po deszczu” shader drogi i skala tarcia mają dać identyczne wartości w ramach pary. Szyba i klip mają się różnić. Na płycie fizyka mokrego kontaktu ma działać przy zerowym globalnym sygnale wilgotności.

Odtworzenie offline: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/weather/test_b183.py`.
Próba porównuje odczytane z kodu zależności stanu zastanego i projekcję kontraktu. Nie uruchamia shaderów ani dźwięku.

## Odbiór w Unity po #12

Przed wdrożeniem sprawdzić bazę dla High clear i overcast w DrivingLab, z tym samym kadrem i fazą piór. Powtórzyć z `-Rq 'rq_wet=1,rq_glassdbg=4'` dla obecnej maski filmu i kropel. To sonda wyglądu istniejącego wspólnego sygnału.
Po wdrożeniu wstrzyknąć próbki z fixture, powtórzyć High clear i overcast, porównać kadr z kabiny i kadr jezdni oraz odsłuchać kolejny cykl wycieraczek. Zanotować wybrany klip i `FrictionScale` z kontaktów ciągnika oraz naczepy na tym samym colliderze przy zmianie wilgotności. Osobno sprawdzić płytę `lab-wet`. Po zmianie wizualnej obejrzeć PNG z tego samego kadru, kontrolując kontrast oznakowania, połysk asfaltu i pole widzenia kierowcy.

Kafle do odświeżenia po B-183: **brak**.
