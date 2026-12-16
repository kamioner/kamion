# B-1302
1. Baza a0ccf72ae. Próba .NET potwierdziła pięć zmian i pusty zakres (WORKING_VALUE). Brak S32, zakres według zlecenia.
Następnie po dodaniu logiki i asercji uruchom `dotnet run --project artifacts/codex-g37-b1302-s25/proba`.
2. DayProfitTarget i próba .NET gotowe, 8/8 PASS. Cel osiągnięty w dniach 0, 2 i 4 (WORKING_VALUE).
Następnie sprawdź testy po zapisaniu przez `Get-Content game/Assets/_Project/Tests/EditMode/B1302Tests.cs`.
3. Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych.
Następnie po zapisaniu NUnit wykonaj `git diff --cached --check`.
4. Dodano trzy testy EditMode i WYNIKI.md. Sprawdzono GUID i git diff --check. Unity UNVERIFIED do odbioru fali.
Lider może powtórzyć próbę przez `dotnet run --project artifacts/codex-g37-b1302-s25/proba`, następnie uwzględnić Game.Tests.B1302Tests w odbiorze.
