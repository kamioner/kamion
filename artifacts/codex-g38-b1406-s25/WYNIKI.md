# B-1406 — wynik offline PASS

Gałąź codex-g38-b1406-s25. Start febbc8e81 zawiera bazę a2b6e13f4.
SDK 10.0.404. Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g38-b1406-s25/proba`.
MSBuild kopiuje FuelQuote, RefuelVolume i FuelReserveTarget do obj i kompiluje kopie. Brak atrap silnika i zależności Unity.

## Porównanie WORKING_VALUE

Pojemność 60 l, stan 20 l, trasa 55 l, końcowa rezerwa 10 l, cena 5 PLN/l.
Przed zmianą [FuelQuote](przed.log) przy ręcznie obliczonym żądaniu 45 l zwrócił 40 l za 200 PLN. Nie zwracał niedoboru.
Po zmianie [próba](po.log) potwierdziła dolewkę 40 l za 200 PLN, stan przed wyjazdem 60 l i niedobór 5 l względem celu 65 l.
Koszt pochodzi z FuelQuote bez dodatkowego zaokrąglania. Przy braku ceny pozostaje null, litry podaje RefuelVolume.
Próba sprawdza też pełny bak, wystarczający zapas, dokładne wypełnienie, 0,25 l za 1,28075 PLN, kolejność remisów, brak zmian wejścia, niepoprawne dane i przepełnienie sumy.

## Nowe pliki

- game/Assets/_Project/Gameplay/FuelReserveTarget.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1406Tests.cs i .meta
- artifacts/codex-g38-b1406-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

## Odbiór

Unity UNVERIFIED zgodnie z D107. Lider uruchamia osiem testów Game.Tests.EditMode.B1406Tests w zbiorczym odbiorze fali. Bez zmian UI, scen, danych ani istniejących kontraktów. Bez wizualnego QA i testów GIS. Zakres kwot ogranicza decimal używany przez FuelQuote.
