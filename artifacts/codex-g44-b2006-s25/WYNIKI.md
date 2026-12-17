# B-2006 · odbiór offline

PASS w .NET SDK 10.0.404 na gałęzi codex-g44-b2006-s25. Start e856aa9e0d zawiera e2bbd0c2d4. Brak BACKLOG-S39.md, zakres według karty.

`dotnet run --project artifacts/codex-g44-b2006-s25/proba`

Projekt kopiuje CargoFit.cs i ReceiptDefectUnion.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. [Pełny log](log.txt).

## Porównanie WORKING_VALUE

Dla (A, mokry), (A, zgnieciony), (A, mokry) model odniesienia liczy surowe wpisy. To symulacja bazowa w Program.cs. Asercje potwierdziły oczekiwane wyniki.

| Miara | Przed | Po dla Pallets |
|---|---|---|
| Razem | 3 wpisy | 1 karton A |
| mokry | 2 wpisy | 1 karton |
| zgnieciony | 1 wpis | 1 karton |

A ma obie przyczyny. null i nieznany bit (9) dają Unknown, None daje Incompatible. Oba statusy blokują liczenie i zwracają Data równe null. Pusta lista dla Pallets daje 0. Sprawdzono też niezmienność wejścia, kolejność Ordinal, rozróżnianie wielkości liter, wspólną przyczynę i błędne dane.

Jedno wywołanie obejmuje jedną dostawę. Przyjęto dokładne klucze tekstowe, brak listy lub puste i białe pola powodują wyjątek po akceptacji deklaracji. Liczba kartonów i liczności przyczyn są ograniczone przez Count listy wejściowej (int), dodawanie w checked. Granicy int nie testowano obciążeniowo. Brak operacji finansowych i czasowych.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptDefectUnion.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B2006Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, log.txt, proba/Program.cs i proba/proba.csproj

Oba GUID występują po razie w Assets. Bez zmian UI i profilu. Unity i EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B2006Tests przy odbiorze fali. Bez visual-qa i testów GIS w tej próbie czystego C#.
