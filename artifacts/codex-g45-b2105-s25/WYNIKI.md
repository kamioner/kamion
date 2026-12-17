# B-2105 · rozdział palet

Wszystkie dane prób to WORKING_VALUE. Przed zmianą CargoFit.Check dla Pallets zwracał tylko ocenę zgodności i braki cech. Po zmianie Split zachowuje ocenę i zwraca przydziały oraz resztę.

| declared | przed | po dla 2 palet, T do X w minucie 10, 3 miejsca, [10,11) |
|---|---|---|
| null | Unknown | bez przydziałów, reszta 2 |
| None | Incompatible | bez przydziałów, reszta 2 |

Pallets przed daje Compatible. Po zmianie dla 11 palet do X w [10,12) wynik Compatible to Z 2 i a 3 w minucie 10, A 4 w minucie 11. Reszta 2, suma 11. Pominięto kursy z 9 miejscami w minutach 9 i 12, cel x z 9 miejscami oraz pełny kurs. Odwrócenie wejścia daje ten sam wynik, wejście bez zmian. Przy 0 miejsc lub [10,10) zostają obie palety. Dla long.MaxValue palet i miejsc 1 oraz long.MaxValue drugi kurs bierze long.MaxValue − 1, reszta 0.

Przyjęto nieujemne minuty i liczby, unikalne ID kursów w całej liście, opcjonalny koniec wyłączny. Błędne argumenty powodują wyjątki ArgumentException lub pochodne. Wiersze kursów sprawdzane tylko dla Compatible. Testy obejmują też pustą partię, null listy, duplikat, brak ID, ujemne miejsca i wielkość partii oraz odwrócone okno.

## Odtworzenie
- `dotnet run --project artifacts/codex-g45-b2105-s25/proba` na SDK 10.0.404. Kopie modelu i CargoFit zgodne bajtowo z Assets. Bez atrap gry. Checks.cs powtarza przypadki NUnit z prostymi asercjami Probe. przed.log i po.log zawierają oceny oraz w drugim logu wynik 55 asercji.
- budget.log potwierdza 77 zdanych prób GIS przez wgpy.cmd. Komenda w STATUS.md.
- Brak BACKLOG-S40 i rozwinięcia $p oraz $q. Użyto Gameplay/DockTransferSplit.cs i Tests/EditMode/B2105Tests.cs pod game/Assets/_Project, oba z .meta.
- Bez zmian UI i ekonomii. Unity, EditMode oraz visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B2105Tests przy odbiorze fali.
