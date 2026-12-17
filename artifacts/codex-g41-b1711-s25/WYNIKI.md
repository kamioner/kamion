# B-1711 · codex-g41-b1711-s25

Start 36f0a0379 zawiera bazę 56bd151e3. Dowody lokalne w tym worktree.
Pliki w game/Assets/_Project to Gameplay/ChillPowerInterruptions.cs i Tests/EditMode/B1711Tests.cs z własnymi .meta. Oba GUID-y unikalne w Assets.
W katalogu raportu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

## Odtworzenie

`dotnet run --project artifacts/codex-g41-b1711-s25/proba`

SDK 10.0.404. Projekt kopiuje CargoFit.cs i ChillPowerInterruptions.cs do obj/copy przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy [przed.log](przed.log) pochodzi z próby 5726214b1. [po.log](po.log) kończy się PASS 8 groups. Puste first oznacza brak chwili osiągnięcia progu.

Wartości scenariuszy WORKING_VALUE, przewóz [10,40), próg 5 s. Wcześniej CargoFit podawał wyłącznie zgodność. W obu próbach null daje Unknown, None daje Incompatible, Refrigeration daje Compatible. Tylko ostatni stan uruchamia obliczenia.

| Agregat | Przyłącze | Przerwy przed | Przerwy po | Chwila progu |
|---|---|---|---|---|
| [10,25) | [25,40) | brak pola | 0 | brak |
| [28,40), [10,15) | [19,24) | brak pola | [15,19), [24,28) | brak |
| brak | brak | brak pola | [10,40) | 15 s |

Model przycina okresy do przewozu i sortuje kopię. Wymaga nieujemnych czasów, dodatnich długości i dodatniego progu. Pusta lista oznacza brak pracy, null jest błędem dla Compatible. Dokładna równość osiąga próg również na końcu przewozu. Sprawdzono nakładanie, duplikaty, kolejność wejścia, walidację i long.MaxValue.

## Budżety i odbiór

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

[budzety.log](budzety.log) zawiera 77 zaliczonych testów w 119,11 s. Unity UNVERIFIED zgodnie z D107. Lider uruchomi Game.Tests.EditMode.B1711Tests przy odbiorze fali. Bez integracji widoków, zmian zapisu, buildów i visual-qa.
