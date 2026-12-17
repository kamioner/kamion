# B-1815 · odbiór offline

PASS .NET SDK 10.0.404. Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g42-b1815-s25/proba`.
Projekt proba/proba.csproj kopiuje CargoFit.cs i BulkHaulQuote.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Asercje w proba/Program.cs. Baza gałęzi e2bbd0c2d4 zawiera 36f0a0379 i identyczny CargoFit.

## Porównanie WORKING_VALUE

przed.log (commit 690f1da9d) i po.log zawierają te same 24 wejścia. Przed zmianą CargoFit podawał tylko zgodność. Po zmianie null daje Unknown, None daje Incompatible (po 8 bez kwoty), LooseBulk daje 8 wycen. Stawki 501 gr/t do 1000 kg i 250 gr/t za nadwyżkę.

|kg|min gr|przed gr|po gr|
|---:|---:|---:|---:|
|0|100|brak|0|
|1|100|brak|100|
|500|0|brak|251|
|999|0|brak|500|
|1000|0|brak|501|
|1001|0|brak|501|
|1002|0|brak|502|
|2000|0|brak|751|

Dla 1 kg dopłata wynosi 99 gr. Dodatkowa próba 0,3 + 0,2 gr daje 1 gr. Sprawdzono błędne taryfy, ujemne dane, granicę long i przepełnienie. Przyjęto rosnące górne granice z null na końcu. Błędy argumentów i przepełnienia zgłaszane wyjątkami po kontroli zgodności.

## Pliki i odbiór

W game/Assets/_Project dodano Gameplay/BulkHaulQuote.cs i Tests/EditMode/B1815Tests.cs wraz z .meta. Pozostałe pliki w katalogu raportu obejmują STATUS.md, WYNIKI.md, próbę i trzy logi. Cztery zestawy GIS przez wgpy.cmd zgodnie z komendą w STATUS.md przeszły (budget.log, 77 passed in 103.81s).

Bez księgowania, integracji UI i zmian profilu. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B1815Tests przy odbiorze fali 42.
