# B-1407 · codex-g38-b1407-s25

Start gałęzi febbc8e81 zawiera wskazaną bazę a2b6e13f4. Próba offline PASS na SDK 10.0.404.

## Odtworzenie

`dotnet run --project artifacts/codex-g38-b1407-s25/proba`

Projekt kopiuje do obj rzeczywiste FuelQuote.cs, RefuelVolume.cs i FuelLastSafeStop.cs przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy w przed.log (commit 7c7b900fe), porównanie i wynik asercji w po.log.

## Pomiar WORKING_VALUE

Bak 50 l, start 30 l, rezerwa 5 l, cena z wejścia 6,12345 PLN/l.

| Stacja | Zużycie od startu (l) | Pozostało (l) | Bazowa dolewka (l) | FuelQuote (PLN) | Po zmianie |
|---|---:|---:|---:|---:|---|
| 1 | 10 | 20 | 30 | 183,70350 | wcześniejsza |
| 2 | 25 | 5 | 45 | 275,55525 | wybrana |
| 3 | 26 | 4 | 46 | 281,67870 | poniżej rezerwy |

Baza wyceniała pojedyncze postoje bez wyboru. Nowy wynik zwraca indeks 1 liczony od zera, 5 l na miejscu, 45 l do pełna i 275,55525 PLN bez zaokrąglania. Przy remisie zostaje pierwszy wpis. Brak ceny daje null w CostPln i objętość z RefuelVolume. Brak osiągalnej stacji daje null całego wyniku. Malejące zużycie odrzucamy. Próba sprawdza też pełny bak, części litra, brak mutacji, przepełnienie, ujemne i niefinitywne dane. Obowiązuje zakres decimal źródłowego FuelQuote.

## Dodane pliki

- game/Assets/_Project/Gameplay/FuelLastSafeStop.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1407Tests.cs oraz .meta
- artifacts/codex-g38-b1407-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Oba GUID unikalne w game/Assets. Bez zmian UI, profilu, scen i źródeł wyceny. Bez build_world, pytest GIS i visual-qa. Unity UNVERIFIED według D107. Lider uruchamia Game.Tests.EditMode.B1407Tests przy odbiorze fali 38.
