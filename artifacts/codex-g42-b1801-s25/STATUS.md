Baza 36f0a0379, brak S37. CargoFit zwrócił 6 werdyktów bez masy (przed.log).
Dalej po dodaniu kalkulatora: `dotnet build artifacts/codex-g42-b1801-s25/proba`
Kalkulator skompilowany na kopii z CargoFit. Iloczyn w Int64, remis po obcięciu do kg.
Dalej: `dotnet run --project artifacts/codex-g42-b1801-s25/proba`
Poprawiono argumenty próby int.MaxValue. 15 prób .NET PASS. Dodano odpowiedniki NUnit do odbioru fali.
Dalej: `git diff --check 36f0a0379`
Budżety 77/77 PASS, GUID unikalne, raport zapisany. Unity UNVERIFIED.
Lider po zajęciu slotu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`
