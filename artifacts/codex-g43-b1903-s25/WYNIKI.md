# B-1903 · odbiór offline

PASS na .NET SDK 10.0.404, C# 9. Baza e2bbd0c2d4 bez BACKLOG-S38, zakres według karty w zleceniu.
Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g43-b1903-s25/proba`.
Projekt kopiuje rzeczywiste CargoFit.cs i CrateGradeGate.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity.

## Dane WORKING_VALUE i wyniki

Punkt P, typ T, r wymaga naprawy, n powoduje odmowę. Wejście i wynik samego CargoFit w przed.log, powtórzenie i wynik bramki w po.log.
Dla null pozostaje Unknown, dla None Incompatible, w obu przypadkach 0 ocen. Dla Pallets pozostaje Compatible, liczba ocen wzrosła z 0 do 5. Baza nie obsługiwała oceny sztuk.

| ID | Typ | Wady | Po |
|---|---|---|---|
| a | T | x,r,n | odmowa z powodu n |
| b | T | x,r | nieznana wada x |
| c | T | r | naprawa |
| d | T | brak | przyjęcie |
| e | t | brak | brak tabeli, wynik nieznany |

Wyniki i szczegóły wad uporządkowane według ID ordinal. Brak tabeli oznacza brak wpisu w kolekcji. Pusta tabela istnieje. Powtórzone ID sztuk, tabel wybranego punktu lub reguł są błędem. Próba obejmuje też niezmienność wejścia, zmianę wielkości liter, pusty ID wady i niedozwoloną wartość int.MaxValue. Bramka nie sumuje kwot, czasu ani liczników, więc nie ma arytmetyki grożącej przepełnieniem. Karta nie podaje taryf, okien ani limitów do zastosowania. Bez księgowania i integracji widoków.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/CrateGradeGate.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1903Tests.cs i .meta
- W tym katalogu proba/Program.cs, proba/proba.csproj, przed.log, po.log, budzet.log, STATUS.md i WYNIKI.md.

Cztery zestawy GIS przez wgpy.cmd, komenda w STATUS.md. Wynik w budzet.log, 77 zaliczonych w 89,17 s.
Unity i visual-qa UNVERIFIED zgodnie z D107. Bez zmian wizualnych. Lider uruchamia B1903Tests w zbiorczym EditMode.
