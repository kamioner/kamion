# B-1507 · codex-g39-b1507-s25

Baza febbc8e81 nie zawiera BACKLOG-S34. Zakres według karty. Odbiór offline zaliczony.

## Próba

`dotnet run --project artifacts/codex-g39-b1507-s25/proba`

SDK 10.0.404. Projekt kopiuje rzeczywiste TruckBayFit.cs i BayBestUse.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Logi [przed](before.log) i [po](after.log).

Wszystkie dane scenariuszy są WORKING_VALUE. Pojazd 10 × 2 m, łączny zapas 1 m na każdej osi.

| ID | Wymiary m | Wolna | Przed, Fits | Po |
|---|---|---|---|---|
| large | 15 × 4 | tak | true | 60 m², większa |
| busy | 10 × 3 | nie | false | pominięta |
| narrow | 12 × 2,5 | tak | false | za wąska |
| first | 11 × 3 | tak | true | wybrana, 33 m² |
| second | 11 × 3 | tak | true | remis, druga |

Fits zwracał trzy dopasowania bez rankingu. Select zwrócił first na granicy obu osi. W osobnej próbie zajęta 11 × 3 m pasowała, wygrała wolna large. 10/10 PASS oraz kontrola braku mutacji. Pusta lista lub same zajęte dają NoFree, wolna zbyt wąska daje NoFit. Przyjęto, że błędny rekord także wśród zajętych unieważnia całe wejście (InvalidInput). Bez wyboru ID jest null, pole 0.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BayBestUse.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1507Tests.cs i .meta
- artifacts/codex-g39-b1507-s25/ zawiera STATUS.md, WYNIKI.md, before.log, after.log, proba/Program.cs i proba/proba.csproj.

GUID unikalne w game/Assets. Bez zmian UI, profilu, scen i źródła Fits. Unity i trzy testy NUnit EditMode UNVERIFIED. Lider uruchamia EditMode przy odbiorze fali D107. Bez visual-qa i testów GIS. Zmiana dotyczy wyłącznie logiki C#.
