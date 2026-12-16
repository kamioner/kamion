# B-1403 · zastępcza naczepa

Baza a2b6e13f4 bez BACKLOG-S33. Zakres według karty. Wszystkie dane prób i liczby przypadków mają status WORKING_VALUE.

## Odtworzenie
Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g38-b1403-s25/proba`.
SDK 10.0.404, kod wyjścia 0. Projekt kopiuje rzeczywiste CargoFit.cs i CargoFallbackFleet.cs do obj/source przed kompilacją. Brak atrap silnika i zależności Unity.

## Wynik
- [Przed](przed.log) zawiera wejście i werdykty CargoFit.Check dla palet. Z 7 pozycji 4 były zgodne (w tym awaryjna i zajęta), 2 nieznane, 1 niezgodna. Model nie wybierał zamiennika.
- [Po](po.log) na tym samym wejściu zostały 2 dostępne zgodne zamienniki. Wygrywa zwykla (0 dodatkowych cech) przed chlodnia (1). UnknownIds w kolejności brak, bit. Awaria na pierwszej pozycji została pominięta mimo flagi dostępności.
- 8/8 prób .NET przeszło wraz z kontrolą niezmienności wejścia. Remis wygrywa pierwsza pozycja. None dopuszcza pusty zestaw. Null i nieznany bit w wymaganiach dają Unknown dla wszystkich dostępnych zamienników.

## Pliki i ograniczenia
- game/Assets/_Project/Gameplay/CargoFallbackFleet.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1403Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Wywołujący przekazuje dostępność i ID awarii. Puste ID są pomijane. UnknownIds dotyczy tylko dostępnych kandydatów po wykluczeniu awarii. Brak potwierdzonego zamiennika daje null. Bez integracji widoków, zapisu i zmian CargoFit.
Unity i NUnit EditMode UNVERIFIED według D107. Lider uruchamia B1403Tests przy odbiorze fali 38. Bez visual-qa i testów GIS w tej próbie czystego C#.
