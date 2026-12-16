# B-1501 · codex-g39-b1501-s25

Na bazie febbc8e81 brak BACKLOG-S34.md. Zastosowano zakres z karty. DockEdgeClearance.TryMeasure zwraca false przy braku danych, błędnej geometrii lub przepełnieniu. Przy poprawnym pomiarze Fits pochodzi z DockEnvelope.Fits. Kierunek jest zgodny dla bezwzględnej różnicy po normalizacji poniżej π/2. Przód rampy to lokalne +Z ku placowi.

## Próba offline

`dotnet run --project artifacts/codex-g39-b1501-s25/proba`

SDK 10.0.404. Projekt kopiuje rzeczywiste DockEnvelope.cs oraz DockEdgeClearance.cs do obj przed kompilacją. Jedyna zależność to System, bez atrap silnika. Wejścia WORKING_VALUE i wyniki w [przed.log](przed.log) oraz [po.log](po.log). Baza dawała tylko Fits. Po zmianie 5/5 decyzji zgodnych, 8/8 błędnych wejść odrzuconych. Tolerancja 0,25 m na krawędź.

| Próba | Fits przed → po | Kierunek | Lewa m | Prawa m | Przód m | Tył m |
|---|---|---|---:|---:|---:|---:|
| Wystaje z lewej | nie → nie | tak | −0,25 | 2,75 | 1,25 | 3,25 |
| Całość obrócona o π/2 | nie → nie | tak | −0,25 | 2,75 | 1,25 | 3,25 |
| Styk | tak → tak | tak | 0 | 2,5 | 1,25 | 3,25 |
| Naczepa w poprzek | nie → nie | nie | 0,25 | 0,25 | 3,25 | 3,25 |
| Skośnie | nie → nie | tak | −0,75 | 1,25 | 2,05 | 2,05 |

## Budżety

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

[gis.log](gis.log) zawiera komunikat Windows 0x8007000e podczas zapytania WMI w platform.py. Pytest kontynuował i zakończył 77 passed w 159,08 s.

## Pliki i odbiór

Pod game/Assets/_Project dodano Gameplay/DockEdgeClearance.cs i Tests/EditMode/B1501Tests.cs z osobnymi .meta. W katalogu raportu znajdują się STATUS.md, WYNIKI.md, trzy logi oraz proba/Program.cs i proba/proba.csproj. Bez zmian źródła Fits, UI, profilu i scen.

Unity UNVERIFIED zgodnie z D107. Bez renderów i visual-qa. Lider uruchamia B1501Tests w zbiorczym EditMode fali 39.
