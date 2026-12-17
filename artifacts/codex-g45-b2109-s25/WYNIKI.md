# B-2109 • odbiór offline

Gałąź codex-g45-b2109-s25. W karcie pozostały $p i $q, brak BACKLOG-S40.md. Przyjęto game/Assets/_Project/Gameplay/DockTransferBay.cs i game/Assets/_Project/Tests/EditMode/B2109Tests.cs wraz z .meta.

Wszystkie dane prób to WORKING_VALUE. Minuty od wspólnej epoki, przedziały [od, do). Wynik dla obu skórek zwraca DockTransferBay.Find. Tylko Available zawiera ID i termin.

| Wejście | CargoFit przed | Wynik po |
|---|---|---|
| null, brak harmonogramu | Unknown | Unknown |
| None, brak harmonogramu | Incompatible | Incompatible |
| Pallets, A [0,30), przyjazd 5, czas 10 | Compatible | A [5,15) |
| Pallets, B [0,30), zajęte [25,30), [4,6), [0,12), [10,15), przyjazd 2, czas 10 lub 11 | Compatible | B [15,25) lub NoSlot |
| Pallets, A [20,30), [0,5), [15,20), zajęte [2,16), przyjazd 0, czas 12 | Compatible | A [16,28) |
| Jak wyżej z wolnymi Z i a [0,30), dwie kolejności | Compatible | Z [0,12) w obu |
| Pallets, null bram, ujemny przyjazd, zerowy czas, powtórzone ID lub [2,2) | Compatible | InvalidInput dla każdego |
| Pallets, X [0,M), M = long.MaxValue, przyjazd M−1, czas 2 lub 1 | Compatible | NoSlot lub X [M−1,M) |

Przyjęto unikalne niepuste ID, nieujemny czas od epoki i dodatnią długość. Stykające się i nakładające okna tworzą ciągły okres pracy. Błąd jednej bramy unieważnia harmonogram. Puste tablice są poprawne. Brak reprezentowalnego końca oznacza NoSlot.

## Weryfikacja

- dotnet run --project artifacts/codex-g45-b2109-s25/proba • SDK 10.0.404, kontrola przepełnień, kopie modelu i CargoFit bez atrap. run.log zawiera PASS dla 15 przypadków (stan, ID i obie granice), 2 kontroli kolejności oraz 10 000 porównań z niezależnym sprawdzaniem każdej minuty jednej bramy (ziarno 2109). Program.cs zawiera dane i asercje. Kopie dotyczą tej rewizji.
- wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py • budget.log, 77 zaliczonych w 68,19 s.
- Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez wizualizacji, integracji UI i zmian ekonomii. Lider uruchamia B2109Tests podczas odbioru fali.
