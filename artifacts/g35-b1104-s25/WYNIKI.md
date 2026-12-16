# B-1104 · codex-g35-b1104-s25
Punkt startowy 630693abc zawiera c250c424d. Baza a4cf10abc, implementacja 70385596c.
## Odtworzenie
`dotnet run --project artifacts/g35-b1104-s25/proba` — SDK 10.0.404, C# 9, PASS dla 7 przypadków.
Projekt proba/proba.csproj kopiuje do obj źródła ApproachCostTotals, ApproachVariance, EmptyLegComparison, OfferMargin, FuelQuote i RefuelVolume. Bez atrap silnika. Asercje w proba/Program.cs.
## Wyniki WORKING_VALUE
Plan 10 km, pomiary 14 km, 6 km i brak, spalanie 20 l/100 km, cena 5 PLN/l.
Przed ([log](przed.log)) model zwracał osobno +4, −4 i null PLN.
Po ([log](po.log)) przekroczenia 4 PLN, oszczędności 4 PLN, saldo 0 PLN, brak tylko dla 00000003-0000-0000-0000-000000000000.
Sam brak i pusta mapa dają null, równy koszt daje 0 PLN. Pozostałe salda wyniosły −4, +4 i +6 PLN.
## Zakres i odbiór
Dodano game/Assets/_Project/Gameplay/ApproachCostTotals.cs i game/Assets/_Project/Tests/EditMode/B1104Tests.cs oraz oba .meta z unikalnymi GUID. Pozostałe pliki to próba, logi, STATUS.md i WYNIKI.md w tym katalogu.
Wywołujący przekazuje mapę DeliveryId (Guid) dla wybranych kursów firmy, także wpisy niepełne. Agregacja czyta wyłącznie DifferencePln. Bez zmian UI, profilu i scen.
[Budżety](budzet.log) 77/77 przez wgpy.cmd, pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py.
Unity UNVERIFIED zgodnie z D107. Lider uruchamia cztery testy B1104Tests w zbiorczym EditMode fali 35. Bez visual-qa.
