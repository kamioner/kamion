Baza a2b6e13f4, brak BACKLOG-S33, zakres z karty. CargoFit zwrócił 4 Compatible, 2 Unknown i 1 Incompatible (WORKING_VALUE).
Następnie po dodaniu selektora i asercji wykonaj `dotnet run --project artifacts/codex-g38-b1403-s25/proba`.
Selektor i próba .NET przeszły 8/8 przypadków WORKING_VALUE, bez mutacji. Wybrano zwykla.
Następnie po dopisaniu NUnit wykonaj `git diff --cached --check`.
Dodano 8 przypadków NUnit (WORKING_VALUE) i raport. Unity UNVERIFIED, odbiór zbiorczy lidera.
Powtórzenie offline: `dotnet run --project artifacts/codex-g38-b1403-s25/proba`.
