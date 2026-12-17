1. Baza e2bbd0c2d4 bez S38. Odczyt zasad i CargoFit. Model porównawczy FIFO zapisany w przed.log.
Dalej po dodaniu logiki i asercji uruchom dotnet run --project artifacts/codex-g43-b1909-s25/proba
2. Przydział i bramka CargoFit przeszły próbę .NET. Zaległość 5 -> 2, nadwyżka 2 (WORKING_VALUE).
Dalej po dodaniu przypadków brzegowych i NUnit uruchom dotnet run --project artifacts/codex-g43-b1909-s25/proba
3. Próba rozszerzona PASS. NUnit przygotowane, Unity UNVERIFIED.
Dalej git diff --check e2bbd0c2d4 HEAD
4. GIS 77 passed, raport gotowy. Unity UNVERIFIED do odbioru fali.
Lider po zajęciu slotu w ramach odbioru fali wykonuje pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
