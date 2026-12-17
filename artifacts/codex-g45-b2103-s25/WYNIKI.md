# B-2103 · codex-g45-b2103-s25

Przyjąłem ścieżki Gameplay/DockTransferWalk.cs i Tests/EditMode/B2103Tests.cs pod game/Assets/_Project wraz z .meta, ponieważ karta zawierała $p i $q. BACKLOG-S40 nie występuje w gałęzi.

## Wejścia i wyniki WORKING_VALUE

Graf w metrach obejmuje zamknięte S→T 1 oraz otwarte S→P 1, P→a 4, a→T 1, P→Z 1, Z→B 2, B→T 2 i Z→P 1.

| declared | CargoFit przed | DockTransferWalk.Find po dla S→T |
|---|---|---|
| null | Unknown | Unknown |
| None | Incompatible | Incompatible |
| Pallets | Compatible | Found, S→P→Z→B→T, 6 m |

Przed zmianą CargoFit podawał tylko zgodność. Obie otwarte trasy mają 6 m. Z poprzedza a według StringComparer.Ordinal, również po odwróceniu kolejności wejścia. Cykl nie zmienia wyniku. Sprawdzono brak zmian krawędzi. T→S daje NoPath, S→S daje [S] i 0 m. Graf null, długość 0 i puste ID z wagą −1 dają InvalidInput. S→X o długości long.MaxValue jest poprawne, dalej X→T 1 daje Overflow, a z dodatkowym S→T 3 wygrywa 3 m. Każda próba sprawdza stan, dystans i ciąg ID. Przy braku wyniku dystans jest null i lista pusta.

## Odtworzenie

- dotnet run --project artifacts/codex-g45-b2103-s25/proba
- SDK 10.0.404, C# 9, 12/12 PASS w dotnet.log. Kopie CargoFit i DockTransferWalk poza Assets, bez atrap.
- Cztery zestawy budżetowe GIS przez wgpy.cmd, 77/77 w pytest.log. Komenda w STATUS.md.

Przyjęto całkowite metry long i stan Closed na chwilę zapytania. Graf nie zawiera harmonogramu ani osobnego rejestru węzłów. Wynik wspólny dla obu skórek, bez integracji UI. Unity i EditMode UNVERIFIED zgodnie z D107. Bez zmian wizualnych i bez PNG. Lider uruchamia Game.Tests.EditMode.B2103Tests podczas odbioru fali.
