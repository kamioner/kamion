# B-1405 • codex-g38-b1405-s25

PASS offline. Start f9f5f39e8 zawiera a2b6e13f4. Zakres według karty w zleceniu, brak BACKLOG-S33.md.

## Odtworzenie
`dotnet run --project artifacts/codex-g38-b1405-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i CargoUpgradeReach.cs do obj przed kompilacją. Zależności wyłącznie systemowe, bez atrap silnika. proba/Program.cs zawiera wejścia i asercje. Logi przed.log i po.log.

## Wynik WORKING_VALUE
Przy None dla 6 ofert baza daje 1 zgodną, 3 odmowy i 2 Unknown. Po symulacji chłodzenia są 3 zgodne, 1 odmowa i 2 Unknown. Nowe ID w kolejności wejścia to mleko i jogurt. Palety chłodzone nadal wymagają Pallets. Osobne dodanie Pallets lub LooseBulk daje po 0 nowych ID. Gdy Pallets już jest, chłodzenie daje też zgodność dla palet chłodzonych.

Każde ID występuje raz na cechę według pierwszego pasującego wystąpienia. Sprawdzono brak zmian wejścia, duplikaty, pełne wyposażenie, null i nieznane bity. Wynik dotyczy zgodności sprzętu. Blokady klienta pozostają po stronie wywołującego.

## Pliki i odbiór
Dodano game/Assets/_Project/Gameplay/CargoUpgradeReach.cs i game/Assets/_Project/Tests/EditMode/B1405Tests.cs wraz z unikalnymi .meta. Pozostałe pliki w katalogu raportu obejmują próbę, logi, STATUS.md i WYNIKI.md.
Testy GIS przez wgpy.cmd, zestawy test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge. 77 PASS, log budzety.log.
Unity UNVERIFIED według D107. Lider uruchomi 4 testy B1405Tests w zbiorczym EditMode. Bez zmian UI, profilu i scen, bez visual-qa i buildów.
