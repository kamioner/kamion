Baza 630693abc. Zapisano 9 par WORKING_VALUE, model zwraca osobne wyniki.
Po dodaniu porównania uruchomić `dotnet run --project artifacts/g35-b1113-s25/proba`.
.NET PASS dla 9 par oraz 4 dodatkowych odrzuceń. Dodano PeriodResultDelta.
Po napisaniu NUnit sprawdzić `git diff --cached --check`.
Dodano NUnit EditMode, oba GUID występują po razie w Assets. Kontrola diff czysta.
Sprawdzić zakres do raportu przez `git diff --stat 630693abc HEAD`.
Raport i logi gotowe. Unity UNVERIFIED, odbiór zbiorczy lidera.
Komenda lidera w ramach fali po zajęciu slotu `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
