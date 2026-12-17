1. Baza e2bbd0c2d4 bez S38. CargoFit zwraca trzy stany, bez kwot. Dane WORKING_VALUE w przed.log.
Następnie `Get-Content game/Assets/_Project/Gameplay/CargoFit.cs` i implementacja wyceny.
2. Kalkulator i kopia .NET, pominięto obj w indeksie. Następnie dopisać asercje i wykonać
`dotnet run --project artifacts/codex-g43-b1913-s25/proba`.
3. Próba .NET PASS 5, testy NUnit gotowe do odbioru. WORKING_VALUE 500 gr potrąceń i 300 gr zwrotu.
Następnie `git diff --check e2bbd0c2d4` i raport.
4. Raport gotowy, zgodność kopii potwierdzona. Unity UNVERIFIED do odbioru fali.
Powtórka offline dla lidera `dotnet run --project artifacts/codex-g43-b1913-s25/proba`.
