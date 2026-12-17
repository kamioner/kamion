B-1708. HEAD 36f0a0379 zawiera bazę 56bd151e3. Sprawdzono zasady i D102–D107.
Próba bazowa CargoFit w przed.log rozróżnia trzy deklaracje, bez epizodów.
Dalej po dodaniu modelu: dotnet run --project artifacts/codex-g41-b1708-s25/proba
Model i próba .NET PASS. Pięć epizodów, pierwszy najdłuższy [4,12).
Dalej po dodaniu NUnit: git diff --cached --check
