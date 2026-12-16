1. Baza febbc8e81, brak S34. SequenceEqual na kluczach zapisane w przed.log. Dalej po dodaniu porównania: `dotnet run --project artifacts/codex-g39-b1512-s25/proba`.
2. .NET PASS, 7 porównań i 4 odrzucenia (WORKING_VALUE). Dalej po dodaniu NUnit: `git diff --cached --check`.
