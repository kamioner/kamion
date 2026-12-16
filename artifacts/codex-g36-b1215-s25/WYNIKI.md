# B-1215 · wynik offline

Gałąź codex-g36-b1215-s25, start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31 użyto treści karty.
Komenda z katalogu worktree — `dotnet run --project artifacts/codex-g36-b1215-s25/proba`.
SDK 10.0.404 kopiuje BackhaulIndex, DepartureOffers i ReturnChoiceFallback do proba/obj i kompiluje kopie. Brak atrap silnika i zależności Unity.
Wejścia i liczby prób WORKING_VALUE. Model bazowy sprawdza tylko pierwszą preferencję C dla zgodnej pary. To model porównawczy, nie pomiar UI.
Zapis X→Y [A,B,C], preferencje C,B,A. Logi [przed](przed.log) i [po](po.log).

| Bieżące oferty | Przed | Po |
|---|---|---|
| X→Y A,B | brak | Suggested B |
| Y→X A,B | brak | DifferentPair bez ID |
| X→Y D | brak | NoMatch bez ID |

.NET 6/6 PASS, w tym pominięcie niezapisanego D i małego a, pusta lista i powtórzenie preferencji.
Przyjęto, że ID musi występować w obu zestawach. Wywołujący dostarcza aktualny zestaw i oddzielnie sprawdza dostępność przed akceptacją. Bez zmian profilu, widoków i automatycznej akceptacji.
Pliki pod game/Assets/_Project — Gameplay/ReturnChoiceFallback.cs i Tests/EditMode/B1215Tests.cs wraz z .meta. Artefakty — proba/Program.cs, proba/proba.csproj, oba logi, STATUS.md i WYNIKI.md.
Unity, NUnit EditMode i visual-qa UNVERIFIED (D107, brak zmian wizualnych). Testów GIS nie uruchamiano.
Lider przy odbiorze fali po zajęciu slotu — `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, sprawdzić B1215Tests.
