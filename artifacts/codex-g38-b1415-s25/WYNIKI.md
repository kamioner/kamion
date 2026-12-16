# B-1415 · Zapas czasu na powrót

Weryfikacja offline PASS na gałęzi codex-g38-b1415-s25. Początkowy HEAD febbc8e81 zawiera bazę a2b6e13f4.

`dotnet run --project artifacts/codex-g38-b1415-s25/proba`

SDK 10.0.404, C# 9. Projekt kopiuje rzeczywiste BackhaulIndex.cs i BackhaulDepartureSlack.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy [przed.log](przed.log), powtórzenie i asercje [po.log](po.log).

Wszystkie liczby scenariuszy to WORKING_VALUE. Dla D → B przy czasie 100 s i dojeździe 15 s Find zwrócił A, B, C bez informacji o czasie. Zablokowana X pominięta przed i po.

| ID | Termin (s) | Zapas po zmianie (s) |
|---|---:|---:|
| A | 114 | -1 |
| B | 115 | 0 |
| C | 130 | 15 |

A jest spóźniona. Aby zachować B, trzeba wyjechać teraz. Dodatkowo PASS dla pustej trasy, wszystkich spóźnionych, niezmienności wejść i remisu przez północ (B i C po 2 s, wygrywa B według Find). Małe a nie dostarcza danych A. X pozostaje pominięta także z terminem.

Wywołujący przekazuje unikalne ID czasów (ordinal), dojazd dla każdej oferty i terminy na ciągłej osi symulacji. Brak lub nieprawidłowy czas dostępnej oferty trafia do UnknownIds. Nadmiarowe ID spoza trasy są pomijane. Wynik wspólny dla obu skórek, bez podłączenia widoków i zmian profilu.

## Nowe pliki

- game/Assets/_Project/Gameplay/BackhaulDepartureSlack.cs i .cs.meta
- game/Assets/_Project/Tests/EditMode/B1415Tests.cs i .cs.meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj

Unity UNVERIFIED według D107. Lider uruchamia Game.Tests.EditMode.B1415Tests w zbiorczym odbiorze fali 38. Bez visual-qa, build_world i testów GIS. Zmiana dotyczy tylko logiki C#.
