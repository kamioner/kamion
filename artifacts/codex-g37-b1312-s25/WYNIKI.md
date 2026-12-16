# B-1312 — limit wydatków na paliwo
Gałąź codex-g37-b1312-s25. Start a2b6e13f4 zawiera a0ccf72ae, zależności próby identyczne.
Pliki w game/Assets/_Project/ obejmują Gameplay/OfferFuelCeiling.cs i Tests/EditMode/B1312Tests.cs wraz z .meta. Oba GUID unikalne w Assets.
W katalogu raportu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i logi przed.log, po.log, gis.log.
Komenda z katalogu worktree — `dotnet run --project artifacts/codex-g37-b1312-s25/proba`.
SDK 10.0.404 kopiuje do obj źródła OfferMargin, FuelQuote, RefuelVolume oraz po zmianie OfferFuelCeiling. Brak atrap silnika. Bazowa próba w 98d6bf098.
Dane WORKING_VALUE w PLN. Puste pola w logach oznaczają null. Wypłata 100, koszt 75 dawały wynik 25 bez oceny celu.
Po zmianie cel 30 daje limit 70 i zapas −5. Cel 101 daje limit −1 i zapas −76. Ujemny limit oznacza cel nieosiągalny nawet przy darmowym paliwie.
Bez prognozy zapas jest null. Cel 30 daje MissingEstimate, a 101 nadal UnreachableTarget. Koszt 70 przy celu 30 mieści się dokładnie w limicie.
Cel 30,01 przy koszcie 69,95 daje 0,04 zapasu. PASS dla 6 przypadków, pustego wejścia, kolejności przy remisie i braku mutacji.
GIS — 77 PASS w 168,11 s. Komenda w STATUS.md, log w gis.log.
Unity i 5 testów NUnit UNVERIFIED zgodnie z D107. Bez zmian UI, profilu i scen, bez prób wizualnych.
Lider po integracji fali i zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
