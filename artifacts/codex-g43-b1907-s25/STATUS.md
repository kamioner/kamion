# B-1907
Baza e2bbd0c2d4, brak BACKLOG-S38. Zakres z karty. Model bazowy to samo CargoFit.Check(Pallets, declared), bez wyboru punktu i bez braków punktów.
Wejścia WORKING_VALUE dla null, None i Pallets. Zestaw A/X × 2, B/Y × 3. Punkty (ID, metry, limit, pary).
- Remis i odrzucenia: a/20/5/obie, Z/20/5/obie, C/1/4/obie, D/2/3/A-Y+B-X, A/21/5/obie.
- Tylko C (suma ponad limit), osobno lista pusta.
Przed dla każdego zestawu punktów odpowiednio Unknown, Incompatible (brak Pallets), Compatible. Wskazanych punktów 0 według kontraktu.
Następnie: Get-Content game/Assets/_Project/Gameplay/CargoFit.cs
Dodano Match i dwa unikalne GUID. Kolejność według metrów i ID, braki według właściciela i typu.
Następnie: Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/CrateHubMatch.cs artifacts/codex-g43-b1907-s25/proba
Napisano 5 testów EditMode (UNVERIFIED), skopiowano obie klasy do próby SDK.
Następnie: dotnet run --project artifacts/codex-g43-b1907-s25/proba
Próba .NET PASS, GIS 77/77. Raport i logi zapisane. Unity UNVERIFIED.
Następnie lider przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
