# B-1410 — odbiór offline

Gałąź codex-g38-b1410-s25, start febbc8e81 zawiera bazę a2b6e13f4. Próba .NET SDK 10.0.404 przeszła.

`dotnet run --project artifacts/codex-g38-b1410-s25/proba`

Dane WORKING_VALUE. Bak 60 l, stan 30 → 50 l, żądanie 20 l, cena 5 PLN/l.
W [bazie](baza.log) FuelQuote zwrócił 20 l za 100 PLN i 10 l za 50 PLN.
[Log po zmianie](proba.log) potwierdza te same wyceny oraz różnicę −10 l, −50 PLN i LitresChanged = true.

Próba obejmuje też pełny bak, remis, wzrost o 0,125 l za 0,640375 PLN, cenę zero, zerowe żądanie, brak ceny i niezmienność wejścia. Dla jednego zamówienia obowiązuje kolejność przed → po bez sortowania. Brak ceny daje null. Ujemne wartości, niefinitywne litry i stan powyżej pojemności powodują ArgumentOutOfRangeException.

## Pliki

- game/Assets/_Project/Gameplay/FuelOrderRevision.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1410Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, baza.log, proba.log, proba/Program.cs i proba/proba.csproj.

MSBuild kopiuje FuelQuote, RefuelVolume i FuelOrderRevision do obj i kompiluje kopie. Brak atrap silnika i zależności Unity. Oba GUID występują po jednym razie w game/Assets.
Unity i NUnit EditMode UNVERIFIED według D107. Lider uruchamia testy zbiorczo przy odbiorze fali 38. Bez zmian wizualnych, bez visual-qa i testów GIS.
