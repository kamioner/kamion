# B-1514 · codex-g39-b1514-s25

Start 79f9822c2 zawiera febbc8e81. Brak BACKLOG-S34, zakres według karty.
W game/Assets/_Project dodano Gameplay/GateReturnLookup.cs i Tests/EditMode/B1514Tests.cs oraz oba .meta z unikalnymi GUID. W katalogu raportu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

## Odtworzenie

`dotnet run --project artifacts/codex-g39-b1514-s25/proba`

SDK 10.0.404 kopiuje do obj rzeczywiste GateReturnLookup, GateWaypoint, CompanyDirectory, DeliveryReceipt i DeliveryLedger. Bez atrap silnika, bez odczytu profilu. Dane powstają przez CompanyDirectory i GateWaypoint.TryCreate. Trzy znaki oznaczają kolejno region, firmę i bramę. XXX oznacza brak wpisu. Indeksy od zera.

## Wynik

10 prób WORKING_VALUE. Wejścia i wyniki w przed.log (commit a7e46c566, uproszczony model porównawczy po CompanyId pomijający luki, przygotowany do próby) i po.log (10/10 PASS, w tym kontrola niezmienności planu).

| Plan i start | Przed | Po |
|---|---|---|
| RFA rFA RfA RFa RFA, 0 | indeks 1, 0 pomiędzy, ta sama brama | indeks 3, 2 pomiędzy, zmiana A na a |
| RFA RFA, 1 | koniec | EndOfPlan |
| RFA XXX RFa, 0 | indeks 2, 1 pomiędzy, zmiana | Gap |
| XXX RFA RFA XXX, 1 | indeks 2, 0 pomiędzy, bez zmiany | indeks 2, 0 pomiędzy, brama A bez zmiany |
| RFA rFA, 0 | indeks 1 | EndOfPlan |
| XXX, 0 | invalid | Gap |
| RFA, -1 lub 1 oraz pusty plan, 0 | invalid | InvalidIndex |
| null, 0 | invalid | InvalidPlan |

Klucze sprawdza katalog. Luka na starcie lub przed pierwszym dopasowaniem blokuje wynik. Poza Found szczegóły pozostają null. Wspólny wynik dla obu widoków, bez integracji UI.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

budzety.log — 77 PASS w 153,98 s. git diff --check bez błędów.
Unity UNVERIFIED (D107). Bez visual-qa i buildu. Lider uruchamia B1514Tests w zbiorczym EditMode fali 39.
