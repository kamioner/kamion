# B-1408 — odtworzenie planu paliwa

Gałąź codex-g38-b1408-s25, start febbc8e81 zawiera bazę a2b6e13f4. Odbiór offline PASS.

## Pomiar WORKING_VALUE

Bak 20 l, początkowo 15 l, cena 4 PLN/l. Pary (dolewka, zużycie) w litrach to (10, 12) i (0, 9).

- Przed zmianą FuelQuote wyceniał jedną dolewkę. Z 10 l mieściło się 5 l za 20 PLN. Brak wyniku dla trasy. Zapis w [base.log](base.log).
- Po zmianie z pełnego baku po pierwszym odcinku zostaje 8 l. Przed drugim brakuje 1 l. Koszt wynosi 20 PLN. [Log próby](run.log) zawiera też wyniki przypadków granicznych.

Numeracja od 1. Null w FailedLegNumber oznacza ukończenie. Dolewka przed nieudanym odcinkiem wchodzi do kosztu, zużycie tego odcinka nie obniża stanu. Brak ceny daje null w CostPln przy zachowanej symulacji litrów. Walidacja obejmuje cały plan. Porównania double są bez tolerancji, kwoty decimal bez dodatkowego zaokrąglania.

## Powtórzenie

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g38-b1408-s25/proba`. SDK 10.0.404. Projekt kopiuje FuelQuote, RefuelVolume i FuelPlanReplay do obj przed kompilacją. Brak atrap silnika i zależności Unity. Asercje obejmują też pełny bak, remisy, brak ceny, sumę 0,92625 PLN, pusty plan, niezmienność wejścia i błędne argumenty.

## Dodane pliki

- game/Assets/_Project/Gameplay/FuelPlanReplay.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1408Tests.cs oraz .meta
- W katalogu raportu proba/Program.cs, proba/proba.csproj, base.log, run.log, STATUS.md i WYNIKI.md

Oba GUID występują po jednym razie w metadanych Assets. git diff --check bez błędów. Bez zmian UI, danych i istniejących kontraktów. Testów GIS i wizualnych nie wykonywano. Unity UNVERIFIED zgodnie z D107. Lider uruchamia 7 testów Game.Tests.EditMode.B1408Tests podczas zbiorczego odbioru fali.
