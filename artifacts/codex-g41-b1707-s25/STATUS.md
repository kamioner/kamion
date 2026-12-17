1. HEAD 36f0a0379 zawiera 56bd151e3. Sprawdzono zasady i B-1707. Próba CargoFit zwróciła trzy statusy bez informacji o lukach (przed.log).
Dalej: dotnet run --project artifacts/codex-g41-b1707-s25/proba po dodaniu modelu i asercji.
2. Model i próba .NET PASS. Nachodzenie i styk dały [22,30) i [35,40), pusta historia [10,40). Sprawdzono long.MaxValue.
Dalej: git diff --cached --check po dodaniu testów EditMode i raportu.
