Baza a2b6e13f4, brak S33, zakres z karty. Próba CargoFit WORKING_VALUE dała dwa wskazania Refrigeration i Unknown dla indeksu 2.
Dalej po dodaniu agregacji i asercji uruchomić `dotnet run --project artifacts/codex-g38-b1404-s25/proba`.
CargoBatchCheck i próba .NET PASS. WORKING_VALUE 8 przypadków, w tym brak mutacji i porządek braków.
Dalej po dodaniu NUnit sprawdzić GUID przez `rg "^guid:" game/Assets/_Project/Tests/EditMode/B1404Tests.cs.meta`.
