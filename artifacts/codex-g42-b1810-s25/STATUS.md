# B-1810
1. Przeczytano zasady, D102–107 i kartę. HEAD e2bbd0c2d zawiera 36f0a0379, CargoFit bez różnic. Próba bazowa PASS, 11 przypadków WORKING_VALUE w przed.log.
Następnie po dodaniu modelu i asercji wykonaj `dotnet run --project artifacts/codex-g42-b1810-s25/proba`.
2. Model i próba .NET PASS dla 11 par w obu kolejnościach. Styk 102 kg, odstęp 1 kg, dane WORKING_VALUE.
Następnie po dopisaniu NUnit sprawdź GUID i zakres przez `git diff --cached --check`.
