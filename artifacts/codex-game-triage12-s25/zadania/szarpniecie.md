# B-078 · Pomiar szarpnięcia przy zmianie biegu

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar M (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-078. Punkt odniesienia `tools/physics-runner/Tests/Stage2Tests.cs`.

## Zakres

Dodaj pomiar przyspieszenia wzdłużnego i pochodnej po czasie symulacji w oknie zmiany AMT. Rozróżnij odjęcie momentu, przerwę i ponowne załączenie. Porównaj pusty i załadowany zestaw na płaskim odcinku.

## Dozwolony zapis

- `tools/physics-runner/Tests/G12ShiftJerkTests.cs`

## Odbiór

Na sygnale stałego przyspieszenia wynik zerowy, na liniowym równy nachyleniu. Brak zmiany biegu lub powtórzony czas unieważnia próbę. Wypisz szczyty i fazy, bez ustanawiania progu komfortu.

Uruchom na pierwszym planie.

```powershell
dotnet test tools/physics-runner/Tests/Tests.csproj --filter FullyQualifiedName~G12ShiftJerkTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-szarpniecie-s25/WYNIKI.md. Nie scalaj i nie pushuj.
