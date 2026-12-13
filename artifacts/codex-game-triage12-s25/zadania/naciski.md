# B-073 · Bilans nacisków po zmianie ładunku

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-073. Punkt odniesienia `tools/physics-runner/Tests/CorePhysicsTests.cs`.

## Zakres

W jednej próbie ustal równowagę na poziomej nawierzchni dla pustego zestawu, konfiguracji 40 t i ponownie pustego. Użyj danych konfiguracji i kryterium stabilizacji ze Stage2Tests.

## Dozwolony zapis

- `tools/physics-runner/Tests/G12LoadCycleTests.cs`

## Odbiór

Suma reakcji podłoża odpowiada ciężarowi bez doliczenia siły wewnętrznej siodła. Po powrocie naciski osi zgodne z początkowymi. Wypisz reszty bilansu w N.

Uruchom na pierwszym planie.

```powershell
dotnet test tools/physics-runner/Tests/Tests.csproj --filter FullyQualifiedName~G12LoadCycleTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-naciski-s25/WYNIKI.md. Nie scalaj i nie pushuj.
