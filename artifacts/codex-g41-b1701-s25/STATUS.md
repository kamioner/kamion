1. Baza 36f0a0379 zawiera 56bd151e3. CargoFit zweryfikowany dla 9 kombinacji WORKING_VALUE w przed.log.
Następnie po dodaniu modelu i asercji uruchom `dotnet run --project artifacts/codex-g41-b1701-s25/proba`.
2. Model i próba .NET PASS dla 18 przypadków WORKING_VALUE, w tym remisów i skrajnych int.
Następnie po zapisaniu testów sprawdź GUID komendą `rg "^guid:" game/Assets/_Project/Tests/EditMode/B1701Tests.cs.meta`.
3. Dodano NUnit EditMode (6 przypadków, Unity UNVERIFIED), oba GUID unikalne w Assets. GIS 77/77 PASS.
Następnie sprawdź zakres przez `git diff --stat 36f0a0379 HEAD`.
4. Zakres zgodny z kartą, git diff --check czysty, raport WYNIKI.md gotowy.
Lider po zajęciu slotu przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
