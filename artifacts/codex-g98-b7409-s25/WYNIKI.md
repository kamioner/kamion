# B-7409 — wymiana skrzyń

SHA kodu i testów 677d1578d7d59359421f73e10d83728583113209. Przed zmianą brak modelu i testów B-7409, bez pomiaru bazowego. Po zmianie 47/47 asercji offline w 7 scenariuszach, 77/77 testów budżetowych w 116,99 s.

Zmiany w game/Assets/_Project obejmują Gameplay/BookRelayBranchSwap.cs i Tests/EditMode/B7409Tests.cs wraz z nowymi .meta. Poza grą zmieniono STATUS.md i dodano niniejszy katalog dowodów.

## Dane WORKING_VALUE i wyniki

Start z x dla Z (2 miejsca) i X dla A (1), limit 3. ID porównywane ordinal. Indeksy od zera, -1 oznacza start.

| Próba | Przed i po kolejnych przystankach | Szczyt | Pierwsze przekroczenie |
|---|---|---|---|
| Z wydaje x i przyjmuje r (2), A wydaje X | 3 → 3 → 2 | 3 | brak |
| Z wydaje x, potem próbuje ponownie i przyjmuje r (3) | 3 → 1 → 4 | 4 | 1 |
| Z przyjmuje r (1), A przyjmuje s (2), Z wydaje x | 3 → 4 → 6 → 4 | 6 | 0 |
| Limit 2, bez przystanków | 3 → 3 | 3 | -1 |

Założenia przy braku BACKLOG-S93 w gałęzi. Wywołujący podaje ID do wydania. Zwroty mają własne unikalne ID. Ponowne wydanie oznacza niewykonalność i nie zwalnia miejsc. Szczyt obejmuje dalszą symulację planu. Błędne dane zgłaszają wyjątki argumentów, przekroczenie zakresu long zgłasza OverflowException. Unknown i Incompatible kończą ocenę bez operacji.

## Odtworzenie z katalogu worktree

Kopie modelu i CargoFit w proba. OfflineCases powtarza treść metod bez atrybutów NUnit z lokalnymi asercjami Check. SDK 10.0.404. Logi [offline](offline.txt) i [budżety](budget.txt).

~~~powershell
dotnet run --project artifacts/codex-g98-b7409-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED. Bez Unity, visual-qa i build_world zgodnie z D107 i kartą. Lider uruchamia Game.Tests.EditMode.B7409Tests (7 przypadków) w odbiorze fali i sprawdza XML.
