# B-1112 — PASS offline
Gałąź codex-g35-b1112-s25, start 630693abc (zawiera c250c424d), implementacja 3f3278b7d.
W game/Assets/_Project dodano Gameplay/DayBalanceExtremes.cs i Tests/EditMode/B1112Tests.cs wraz z .meta. Oba GUID unikalne w Assets.
FindMinimum czyta numer dnia i CalculatedClosingPln jednej firmy. Wynik dostępny dla obu skórek. Bez zmian UI, profilu i źródła.

## Próba WORKING_VALUE
Uruchom `dotnet run --project artifacts/g35-b1112-s25/proba`. SDK 10.0.404, kod próby w proba/Program.cs i proba/proba.csproj.
MSBuild kopiuje CashReconciliation, CompanyDaySeries i DayBalanceExtremes do obj przed kompilacją. Brak zależności silnika i atrap.
Wejście od dnia 4 z 10 PLN, dzień 5 −12,25 PLN, dzień 6 bez operacji, dzień 7 +5 PLN. Granica o północy dnia 8 lub 4.
Przed (przed.log) salda dni 4–7 wynosiły 10, −2,25, −2,25 i 2,75 PLN. Przy wcześniejszej granicy seria miała 0 dni.
Po (po.log) te same salda, minimum −2,25 PLN w dniach [5, 6] także dla odwróconej serii. Pusta seria daje null i [].
Cztery zestawy GIS przez wgpy.cmd (budget_0221, typology_0238, world_v31, hero_bridge) — 77 PASS, gis.log.
Unity UNVERIFIED (D107). Lider uruchamia B1112Tests w zbiorczym EditMode fali 35. Bez zmian wizualnych i bez visual-qa.
