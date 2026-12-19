# B-7308 — dostęp do palet

Gałąź codex-g97-b7308-s25. Przed zmianą (4e1b3ce63a) brak modelu i testów B-7308, brak wyniku porównawczego. SHA kodu z NUnit 14ae5b7ec7137bc5cb254fb665f08d49686b7b12. Próba 8c9fad579b.

Zmiany gry w game/Assets/_Project obejmują Gameplay/BalloonMeetDeck.cs i Tests/EditMode/B7308Tests.cs oraz oba nowe .meta (po jednym wystąpieniu GUID w grze). Poza grą STATUS.md i katalog dowodów z proba/, offline.log, gis.log i WYNIKI.md.

## Dane i wyniki

WORKING_VALUE dla A, od drzwi w głąb, rzędy [B,A,B,A,C], [], [C], [a,A,A]. Oczekiwano i otrzymano 3 blokady (0,0,B), (0,2,B), (3,0,a). Pozycja określa paletę jednoznacznie, ID ekipy można powtarzać. Indeksy od zera. Liczbę zwraca Blockers.Count. Pusty pokład, pusty rząd, brak A lub [A,B] dały po 0. Dane pozostają niezmienione. Błędne rzędy i ID przy zgodnym pojeździe dają wyjątek argumentu. Unknown i Incompatible zwracają null zamiast listy. Bez wpływu na ekonomię D102.

.NET SDK 10.0.404 Release, kopie CargoFit i modelu, równoważne metody bez NUnit z własnymi asercjami. Log offline.log — PASS 5 cases, 28 assertions. Log gis.log — 77 passed in 121.64s. Przed zmianą GIS nie mierzono.

## Powtórzenie z katalogu worktree

~~~powershell
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/BalloonMeetDeck.cs artifacts/codex-g97-b7308-s25/proba
dotnet run --project artifacts/codex-g97-b7308-s25/proba/Deck.csproj -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED według D107. Bez build_world i visual-qa. Lider przy odbiorze fali uruchamia EditMode i potwierdza w XML 5 przypadków Game.Tests.EditMode.B7308Tests.
