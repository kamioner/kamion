# B-183 · Przyczepność mokrego asfaltu

Gałąź `codex-g-mokry-asfalt-s25`, baza kodu `fc8c85a75`, implementacja `314f877e7`. Fizyka przeszła odbiór EditMode. Odbiór wizualny i integracja we wczytanym regionie mają status `UNVERIFIED`.
`RoadWetness.cs` i `RoadWetness.cs.meta` dodają stan w Game.Core. `WorldAtmosphere.cs` publikuje istniejący sygnał pogody i czyści stan po wyłączeniu bieżącego środowiska. `UnityGroundQuery.cs` uwzględnia wilgotność po odczycie cache dla oznaczonego suchego asfaltu. `RouteGroundTests.cs` sprawdza kontakty, zmianę sceny i hamowanie.
Przy wilgotności 0 → 1 → 0,5 → 0 ten sam collider dawał przed zmianą **1,00 → 1,00 → 1,00 → 1,00**, a po zmianie **1,00 → 0,625 → 0,8125 → 1,00**. Mokra płyta utrzymała 0,625, żwir 0,70, collider bez znacznika 1,00. Skale `WORKING_VALUE`. Test sprawdza też identyfikator powierzchni, opór toczenia i wartość kanału `_KamionWet.x`.

| Próba na oznaczonym suchym asfalcie | Droga przed | Droga po | Skala kół ciągnika i naczepy przed → po |
| --- | ---: | ---: | --- |
| `rq_wet=0` | 40,95 m | 40,95 m | 1,00 → 1,00 |
| `rq_wet=1` | 40,95 m | 56,58 m | 1,00 → 0,625 |

Zestaw 40 t, start 80 km/h na biegu 11, wybieg 0,50 s, pełny hamulec z ABS, krok 0,01 s. Logi zapisują kontakt, skalę i nacisk kół obu członów na wejściu i przy zatrzymaniu. To pomiar w Unity Editor na płycie testowej, bez nowej normy.
EditMode Win64 `RouteGroundTests` 15 zaliczonych, 0 błędów, 1 pominięty (`dk65-07` bez importu). Cztery bramki budżetowe GIS 77 zaliczonych. Fixture B-183 11 zaliczonych offline.
Dowody: [bazowa sonda](baseline-editmode.log), [hamowanie przed](baseline-brake.log), [EditMode i hamowanie po](after-editmode-brake.log), [bramki GIS](budgets.log), [fixture](weather.log), [VQA](baseline-vqa.log). Początkowy `ENOSPC` na D: ustąpił po zwolnieniu miejsca.
VQA High clear przerwał brak `Assets/_Generated/Truck/Tractor4x2_TRAKT.prefab`. Nie powstały PNG. Porównanie obrazu, w tym kabiny, oraz odsłuch w playerze pozostają otwarte. Kafle do ponownego wygenerowania z tej zmiany: brak.

Lider uruchamia VQA pod slotem heavy na bazie i po zmianie, na tym samym imporcie. Dla każdej sceny powtarza `clear`, `overcast` i `overcast -Rq rq_wet=1`, zapisuje osobne katalogi, ogląda PNG i zestawia z logiem kontaktów. Poniżej kadry kontrolne i przykładowe wywołania (2340 × 1080).
`pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras lab-surfaces,lab-straight,cab-driver -OutputDir <katalog-fazy>`
`pwsh scripts/visual-qa.ps1 -Scene World_dk65-07_High -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Rq rq_wet=1 -Cameras route_s0144 -OutputDir <katalog-fazy>`
