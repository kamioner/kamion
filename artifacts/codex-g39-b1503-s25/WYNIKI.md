# B-1503 · codex-g39-b1503-s25

Baza febbc8e81 bez BACKLOG-S34. Zakres z karty. Wynik offline PASS.

`dotnet run --project artifacts/codex-g39-b1503-s25/proba`

SDK 10.0.404, C# 9. Projekt kopiuje rzeczywiste DockEnvelope.cs i DockHoldWindow.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Program.cs zawiera dane i asercje. Logi [przed](przed.log) i [po](po.log).

Wszystkie liczby scenariusza to WORKING_VALUE. Dok 4 × 10 m, naczepa 2 × 8 m, Z i kąty 0, środek doku w początku układu. Tolerancja 0,25 m na krawędź, limit 2 s. Baza zwracała tylko Fits. Nowa logika dla tych samych wejść daje dodatkowo poniższe wyniki.

| t [s] | X [m] | Fits | Początek [s] | Czas [s] |
|---|---|---|---|---|
|0|1,25|tak|0|0|
|2|1,25|tak|0|2|
|3|1,26|nie|—|0|
|4|1,25|tak|4|0|
|5|1,25|tak|4|1|
|6|—|brak|—|0|
|7|1,25|tak|7|0|
|10|1,25|tak|10|0|
|11|1,25|tak|10|1|

Pusta historia daje brak początku i 0 s. Brak pozycji oznacza null przy znanym czasie. Przyjęto nieujemne, ściśle rosnące czasy. Duplikat, cofnięcie i błędne dane odrzucają całą historię wyjątkiem ArgumentException lub pochodnym. Sprawdzono także obrót π/4 przy środku w doku i brak zmian wejścia. Wynik kończy się na ostatniej próbce, bez interpolacji.

Dodano game/Assets/_Project/Gameplay/DockHoldWindow.cs oraz game/Assets/_Project/Tests/EditMode/B1503Tests.cs z plikami .meta. Oba GUID-y unikalne w sprawdzonych metadanych Assets. W katalogu raportu są też STATUS.md, proba/proba.csproj, proba/Program.cs i logi.

Budżety [gis.log](gis.log) — 77 passed in 134.83s.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

Unity UNVERIFIED (D107). Bez visual-qa i integracji widoków. Lider uruchamia B1503Tests w zbiorczym EditMode po integracji fali.
