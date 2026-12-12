# B-072 · Symetria ogranicznika przegubu

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-072. Punkt odniesienia `tools/physics-runner/Tests/F2CouplingEnergyTests.cs`.

## Zakres

Przygotuj lustrzane stany zestawu przed miękkim ogranicznikiem i tuż za nim przy tym samym module prędkości kątowej. Wyizoluj moment ogranicznika od tłumienia.

## Dozwolony zapis

- `tools/physics-runner/Tests/G12HitchSymmetryTests.cs`

## Odbiór

Moment przywracający po obu stronach ma przeciwny znak i równy moduł w tolerancji istniejącego modelu. W strefie swobodnej nie działa. Zapisz kąt szczytowy i nadmiar względem D59.

Uruchom na pierwszym planie.

```powershell
dotnet test tools/physics-runner/Tests/Tests.csproj --filter FullyQualifiedName~G12HitchSymmetryTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-przegub-s25/WYNIKI.md. Nie scalaj i nie pushuj.
