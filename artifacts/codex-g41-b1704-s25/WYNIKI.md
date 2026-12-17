# B-1704 · codex-g41-b1704-s25

Start 36f0a0379 zawiera 56bd151e3. Offline PASS. Unity UNVERIFIED (D107).
Dodano game/Assets/_Project/Gameplay/ChillPreloadHold.cs oraz game/Assets/_Project/Tests/EditMode/B1704Tests.cs i oba .meta z unikalnymi GUID. W katalogu raportu są STATUS.md, proba/Program.cs, proba/proba.csproj i logi.
SDK 10.0.404 kopiuje rzeczywiste CargoFit.cs i ChillPreloadHold.cs do obj. Bez atrap silnika i bez zależności Unity. Komenda z katalogu worktree
`dotnet run --project artifacts/codex-g41-b1704-s25/proba`

Dane WORKING_VALUE. Pasmo [20,40] w 0,1°C, kontrola i próg po 10 s. Wejścia sekunda:temperatura i ważność w przed.log oraz prog.log. Bazowy CargoFit ocenia tylko wyposażenie. Po zmianie po.log podaje zgodność, zgodę na załadunek, ciągłość i brakujące sekundy.
| Przypadek z Refrigeration | Przed | Po | Ciągłość / brak [s] |
|---|---|---|---|
| 0:20 5:40 10:30, ważność 5 s | Compatible | tak | 10 / 0 |
| 0:20 5:41 6:40, ważność 6 s | Compatible | nie | 4 / 6 |
| 0:20, ważność 10 s | Compatible | nie | 0 / 10 |
| 0:20 5:40, ważność 5 s | Compatible | nie | 0 / 10 |

W każdym wariancie null daje Unknown, None daje Incompatible. Oba blokują obliczenia i zwracają puste czasy. Odczyt musi być aktualny nawet przy zerowym progu. Pomiar w chwili wygaśnięcia może podtrzymać serię. Model sortuje kopię, pomija przyszłość w obliczeniach i odrzuca powtórzone czasy w całej historii. Sprawdzono lukę, granice, błędne dane, brak mutacji i long.MaxValue.
GIS 77 passed w 82,31 s (gis.log). Komenda
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
Bez zmian UI, scen, profilu i CargoFit. Bez visual-qa i buildu. Lider uruchamia B1704Tests w zbiorczym EditMode.
