# B-1702 · codex-g41-b1702-s25

Start 36f0a0379 zawiera wskazaną bazę 56bd151e3. Dowody w tym worktree.

## Odtworzenie

`dotnet run --project artifacts/codex-g41-b1702-s25/proba`

SDK 10.0.404. Projekt kopiuje rzeczywiste CargoFit.cs i ChillSetpointGrid.cs do obj, kompiluje z kontrolą przepełnień. Bez atrap silnika i bez zależności Unity. Program porównuje wynik z sortowaniem według odległości decimal i wartości oraz sprawdza niezmienność tablicy.

## Wyniki

Dane prób WORKING_VALUE, jednostka 0,1 °C. W przed.log sam CargoFit zwrócił 9 Compatible, 3 Unknown i 2 Incompatible, bez nastaw. Na identycznych wejściach w po.log przeszło 14/14 prób. Z 9 Compatible uzyskano 5 Selected, 2 NoOption i 2 InvalidInput. Pozostałe werdykty zachowane.

Przy bieżącej −15 i granicach −20 i −10 remis daje −20 (zmiana −5), a przy −11 wybór to −10 (+1). Skrajne różnice wynoszą ±4294967295. Zmiana to wybrana minus bieżąca. Pusta lista oznacza brak opcji, null lub odwrócone pasmo oznaczają błędne dane. Bez wyboru oba pola liczbowe są null.

Cztery zestawy budżetowe GIS z karty przez wgpy.cmd przeszły 77/77 (gis.log).

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillSetpointGrid.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1702Tests.cs i .meta
- Lokalnie w katalogu zadania STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj.

Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` przy odbiorze fali. Bez zmian widoków, scen i profilu, bez visual-qa i build_world.
