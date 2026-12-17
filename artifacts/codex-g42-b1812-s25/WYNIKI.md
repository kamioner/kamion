# B-1812 · Ile przyjmie odbiorca?

Offline OK. Gałąź codex-g42-b1812-s25 startowała z e2bbd0c2d, zawierającego 36f0a0379.

## Próba

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g42-b1812-s25/proba`.
SDK 10.0.404, C# 9. Projekt kopiuje CargoFit.cs i BulkReceiverSpace.cs do obj przed kompilacją. Brak atrap silnika i zależności od Unity. Model bazowy to samo CargoFit.Check, bez prognozy kg. Kod próby bazowej w 0fec48d47, wejścia i werdykty w przed.log. Pierwszych pięć wierszy PASS w po.log odpowiada im kolejno.

Dane WORKING_VALUE. Pojemność 100 kg, na aucie 60 kg, przyjazd w 10 s. Ruch zapisano jako (sekunda, numer, zmiana kg).

|Próba|Przed|Po (stan silosu, zrzut, reszta w kg)|
|---|---|---|
|80 kg, (10,2,+40), (11,1,+100), (10,1,-30)|Compatible|90, 10, 50|
|Pusty, bez ruchów|Compatible|0, 60, 0|
|80 kg, (10,2,-30), (10,1,+40)|Compatible|OutOfBounds przy 120 kg|
|null|Unknown|Unknown|
|None|Incompatible|Incompatible|

20 przypadków i sprawdzenie kolejności wejścia przeszły. Cztery wskazane zestawy pytest przez wgpy.cmd dały 77 passed w 71,59 s (budzet.log, komenda w STATUS.md).

## Zakres i odbiór

- game/Assets/_Project/Gameplay/BulkReceiverSpace.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1812Tests.cs oraz .meta
- artifacts/codex-g42-b1812-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, budzet.log i proba/{Program.cs,proba.csproj}.

Założenia dla jednego silosu i całkowitych kg oraz sekund. Pojemność dodatnia. Numer operacji nieujemny, unikalny w danej sekundzie. Późniejsze ruchy pomijane. Pierwsze przekroczenie zakresu kończy obliczenie. Tylko Ready zawiera masy. Brak identyfikatorów tekstowych. Bez zmian UI, profilu, scen i CargoFit.

Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B1812Tests podczas odbioru fali.
